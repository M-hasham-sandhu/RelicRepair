using UnityEngine;

namespace RelicRepair
{
    [RequireComponent(typeof(MeshCollider), typeof(MeshRenderer))]
    public sealed class RelicCleaning : MonoBehaviour
    {
        private const int Size = 128;
        private const string ProgressKey = "RelicRepair.Completed.v1";
        [SerializeField] private Camera view;

        private enum ScreenMode { Gallery, Workshop, Complete }
        private ScreenMode mode;
        private Texture2D surface;
        private Material material;
        private MeshRenderer plaque;
        private Collider target;
        private readonly Color32[] pixels = new Color32[Size * Size];
        private readonly Color32[] clean = new Color32[Size * Size];
        private readonly bool[] eligible = new bool[Size * Size];
        private readonly bool[] cleared = new bool[Size * Size];
        private readonly bool[] precisionOnly = new bool[Size * Size];
        private int precisionRemaining;
        private float brushBlockedUntil;
        private MuseumHud.Brush brush = MuseumHud.Brush.Standard;
        private int level;
        private int completed;
        private int total;
        private int touched;
        private int finger = -1;
        private bool painting;
        private bool hasPrevious;
        private Vector2 previous;
        private Vector3 previousHit;
        private MuseumHud hud;
        private ParticleSystem debris;
        private Material debrisMaterial;
        private Texture2D debrisTexture;
        private float nextDebrisTime;
        private AudioSource toolAudio;
        private AudioClip brushSound;
        private AudioClip scratchSound;
        private float nextSoundTime;

        private ArtifactCatalog.Artifact Current => ArtifactCatalog.Levels[level];
        private int Percent => total == 0 ? 0 : 100 * touched / total;
        private int BrushRadius => brush switch
        {
            MuseumHud.Brush.Detail => 4,
            MuseumHud.Brush.Wide => Current.Brush + 6,
            _ => Current.Brush
        };
        private int Unlocked => Mathf.Min(completed + 1, ArtifactCatalog.Levels.Length);

        private void Awake()
        {
            target = GetComponent<Collider>();
            plaque = GetComponent<MeshRenderer>();
            material = plaque.material;
            surface = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            material.mainTexture = surface;
            completed = Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey), 0, ArtifactCatalog.Levels.Length);
            hud = new MuseumHud();
            view.backgroundColor = new Color(.10f, .13f, .11f);
            CreateDebris();
            CreateToolAudio();
            ShowGallery();
        }

        private void ShowGallery()
        {
            mode = ScreenMode.Gallery;
            plaque.enabled = false;
            EndStroke();
            ClearDebris();
        }

        private void StartLevel(int index)
        {
            level = index;
            ClearDebris();
            touched = total = precisionRemaining = 0;
            brushBlockedUntil = 0f;
            brush = MuseumHud.Brush.Standard;
            EndStroke();
            mode = ScreenMode.Workshop;
            plaque.enabled = true;
            var random = new System.Random(System.Guid.NewGuid().GetHashCode());
            var deposits = new Vector4[index < 2 ? 0 : 3];
            for (int i = 0; i < deposits.Length; i++)
            {
                for (int attempt = 0; attempt < 128; attempt++)
                {
                    float u = (float)random.NextDouble() * 1.64f - .82f;
                    float v = (float)random.NextDouble() * 1.64f - .82f;
                    if (!ArtifactCatalog.Contains(Current.Outline, u, v)) continue;
                    bool overlaps = false;
                    for (int j = 0; j < i; j++)
                        if (deposits[j].z > 0f && new Vector2(u - deposits[j].x, v - deposits[j].y).sqrMagnitude < .19f)
                            overlaps = true;
                    if (overlaps) continue;
                    bool elongated = random.Next(2) == 0;
                    deposits[i] = new Vector4(u, v, elongated ? .18f : .13f, elongated ? .11f : .17f);
                    break;
                }
            }
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float u = (x + .5f) / Size * 2 - 1;
                float v = (y + .5f) / Size * 2 - 1;
                eligible[i] = ArtifactCatalog.Contains(Current.Outline, u, v);
                cleared[i] = false;
                precisionOnly[i] = eligible[i] && IsDeposit(u, v, deposits, index);
                if (!eligible[i])
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }
                total++;
                clean[i] = ArtifactCatalog.Finish(Current, u, v);
                float sediment = Mathf.PerlinNoise(x * .055f + level * 9, y * .055f);
                float grain = Mathf.PerlinNoise(x * .46f + 3f, y * .46f);
                byte grit = (byte)(48 + 58 * sediment + 16 * grain);
                if (precisionOnly[i])
                {
                    precisionRemaining++;
                    float fleck = Mathf.PerlinNoise(x * .31f + index * 7, y * .33f);
                    pixels[i] = Color32.Lerp(new Color32(36, 61, 83, 255),
                        new Color32(128, 176, 193, 255), fleck);
                }
                else pixels[i] = new Color32(grit, (byte)(grit * .76f), (byte)(grit * .54f), 255);
            }
            Upload();
        }

        private static bool IsDeposit(float u, float v, Vector4[] deposits, int level)
        {
            foreach (Vector4 deposit in deposits)
            {
                if (deposit.z <= 0f) continue;
                float dx = (u - deposit.x) / deposit.z;
                float dy = (v - deposit.y) / deposit.w;
                float roughness = Mathf.PerlinNoise(u * 17f + level, v * 17f + 11f);
                if (dx * dx + dy * dy < .65f + roughness * .65f) return true;
            }
            return false;
        }

        private void Update()
        {
            view.orthographicSize = Mathf.Max(2f, 1.25f / view.aspect);
            if (mode != ScreenMode.Workshop) return;

            if (Input.touchCount > 0)
            {
                painting = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (finger == -1 && touch.phase == TouchPhase.Began && IsWorkArea(touch.position))
                        finger = touch.fingerId;
                    if (touch.fingerId != finger) continue;
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) EndStroke();
                    else Stroke(touch.position);
                    return;
                }
                EndStroke();
                return;
            }

            if (finger != -1) EndStroke();
            if (Input.GetMouseButtonDown(0)) painting = IsWorkArea(Input.mousePosition);
            if (painting && Input.GetMouseButton(0)) Stroke(Input.mousePosition);
            else EndStroke();
        }

        private static bool IsWorkArea(Vector2 point)
        {
            return MuseumHud.IsArtifactArea(point);
        }

        private void EndStroke()
        {
            finger = -1;
            painting = false;
            hasPrevious = false;
        }

        private void Stroke(Vector2 position)
        {
            if (!IsWorkArea(position) || !target.Raycast(view.ScreenPointToRay(position), out RaycastHit hit, 30f))
            {
                hasPrevious = false;
                return;
            }
            Vector2 point = hit.textureCoord * (Size - 1);
            if (!eligible[Mathf.RoundToInt(point.y) * Size + Mathf.RoundToInt(point.x)])
            {
                hasPrevious = false;
                return;
            }

            int before = touched;
            int precisionBefore = precisionRemaining;
            int steps = hasPrevious
                ? Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(previous, point) / (BrushRadius * .5f)))
                : 1;
            for (int i = 1; i <= steps; i++)
                Stamp(hasPrevious ? Vector2.Lerp(previous, point, (float)i / steps) : point);

            Vector3 sweep = hasPrevious ? hit.point - previousHit : Vector3.zero;
            previous = point;
            previousHit = hit.point;
            hasPrevious = true;
            if (touched == before) return;
            bool scratch = precisionRemaining < precisionBefore || brush == MuseumHud.Brush.Detail;
            EmitDebris(hit, sweep, scratch);
            PlayToolSound(scratch);
            if (Percent >= ArtifactCatalog.CompletionPercent) Complete();
            else Upload();
        }

        private void Stamp(Vector2 point)
        {
            int cx = Mathf.RoundToInt(point.x), cy = Mathf.RoundToInt(point.y);
            int radius = BrushRadius;
            for (int y = Mathf.Max(0, cy - radius); y <= Mathf.Min(Size - 1, cy + radius); y++)
            for (int x = Mathf.Max(0, cx - radius); x <= Mathf.Min(Size - 1, cx + radius); x++)
            {
                int dx = x - cx, dy = y - cy, index = y * Size + x;
                if (dx * dx + dy * dy > radius * radius || !eligible[index] || cleared[index]) continue;
                if (precisionOnly[index] && brush != MuseumHud.Brush.Detail)
                {
                    brushBlockedUntil = Time.unscaledTime + 1.5f;
                    continue;
                }
                cleared[index] = true;
                if (precisionOnly[index]) precisionRemaining--;
                pixels[index] = clean[index];
                touched++;
            }
        }

        private void Complete()
        {
            for (int i = 0; i < pixels.Length; i++)
                if (eligible[i]) pixels[i] = clean[i];
            Upload();

            mode = ScreenMode.Complete;
            EndStroke();
            if (level < completed) return;
            completed = level + 1;
            PlayerPrefs.SetInt(ProgressKey, completed);
            PlayerPrefs.Save();
        }

        private void Upload()
        {
            surface.SetPixels32(pixels);
            surface.Apply(false);
        }

        private void CreateDebris()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;

            const int textureSize = 16;
            debrisTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < textureSize; y++)
            for (int x = 0; x < textureSize; x++)
            {
                Vector2 offset = new Vector2(x + .5f, y + .5f) / textureSize * 2f - Vector2.one;
                debrisTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - offset.magnitude) * 2f)));
            }
            debrisTexture.Apply(false, true);
            debrisMaterial = new Material(shader) { mainTexture = debrisTexture };

            var emitter = new GameObject("Cleaning debris");
            emitter.SetActive(false);
            emitter.transform.SetParent(transform, false);
            debris = emitter.AddComponent<ParticleSystem>();
            var main = debris.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            main.gravityModifier = .24f;
            var emission = debris.emission;
            emission.enabled = false;
            var shape = debris.shape;
            shape.enabled = false;
            var fade = debris.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.75f, .4f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = debrisMaterial;
            renderer.sortingOrder = 10;
            renderer.maxParticleSize = .15f;
            emitter.SetActive(true);
        }

        private void EmitDebris(RaycastHit hit, Vector3 sweep, bool scratch)
        {
            if (debris == null || Time.unscaledTime < nextDebrisTime) return;
            nextDebrisTime = Time.unscaledTime + (scratch ? .04f : .06f);
            Vector3 normal = (view.transform.position - hit.point).normalized;
            Vector3 across = Vector3.ProjectOnPlane(view.transform.right, normal).normalized;
            Vector3 up = Vector3.ProjectOnPlane(view.transform.up, normal).normalized;
            Vector3 push = Vector3.ProjectOnPlane(sweep, normal).normalized;

            if (!debris.isPlaying) debris.Play();
            int count = scratch ? 9 : brush == MuseumHud.Brush.Wide ? 15 : 12;
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle;
                bool chip = i % 3 == 0;
                var particle = new ParticleSystem.EmitParams
                {
                    position = hit.point + normal * .16f,
                    velocity = push * Random.Range(.5f, 1.2f) + across * spread.x * .8f
                        + up * Random.Range(.35f, 1.4f) + normal * Random.Range(.25f, .65f),
                    startLifetime = chip ? Random.Range(.28f, .46f) : Random.Range(.34f, .55f),
                    startSize = chip ? Random.Range(.055f, .085f) : Random.Range(.09f, .14f),
                    startColor = scratch
                        ? new Color32(173, 214, 232, 240)
                        : chip ? new Color32(188, 123, 66, 255) : new Color32(250, 213, 159, 230)
                };
                debris.Emit(particle, 1);
            }
        }

        private void ClearDebris()
        {
            nextDebrisTime = 0f;
            nextSoundTime = 0f;
            if (debris != null) debris.Clear();
            if (toolAudio != null) toolAudio.Stop();
        }

        private void CreateToolAudio()
        {
            if (FindAnyObjectByType<AudioListener>() == null) view.gameObject.AddComponent<AudioListener>();
            toolAudio = gameObject.AddComponent<AudioSource>();
            toolAudio.playOnAwake = false;
            toolAudio.spatialBlend = 0f;
            brushSound = MakeToolSound(false);
            scratchSound = MakeToolSound(true);
        }

        private static AudioClip MakeToolSound(bool scratch)
        {
            const int rate = 22050;
            var samples = new float[scratch ? 2426 : 3749];
            var random = new System.Random(scratch ? 71 : 19);
            float body = 0f;
            float rumble = 0f;
            float bristles = 0f;
            float flutter = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                body += (noise - body) * (scratch ? .31f : .20f);
                rumble += (body - rumble) * .025f;
                bristles += (noise - bristles) * .54f;
                if (i % 41 == 0) flutter = (float)random.NextDouble();
                float t = (float)i / (samples.Length - 1);
                float envelope = Mathf.SmoothStep(0f, 1f, t / .18f)
                    * (1f - Mathf.SmoothStep(0f, 1f, (t - .32f) / .68f));
                samples[i] = ((body - rumble) * .68f + (bristles - body) * .19f)
                    * envelope * (.64f + .36f * flutter);
            }
            var clip = AudioClip.Create(scratch ? "Short bristle swish" : "Broom sweep", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void PlayToolSound(bool scratch)
        {
            if (Time.unscaledTime < nextSoundTime) return;
            nextSoundTime = Time.unscaledTime + (scratch ? .09f : .12f);
            toolAudio.pitch = Random.Range(.92f, 1.08f);
            toolAudio.PlayOneShot(scratch ? scratchSound : brushSound, scratch ? .40f : .55f);
        }

        private void OnGUI()
        {
            if (hud == null) return;
            hud.Begin();
            if (mode == ScreenMode.Gallery)
            {
                int selected = hud.Gallery(completed, Unlocked);
                if (selected >= 0) StartLevel(selected);
            }
            else
            {
                MuseumHud.Action action = hud.Workshop(level, Percent, mode == ScreenMode.Complete, brush, precisionRemaining, Time.unscaledTime < brushBlockedUntil);
                if (action == MuseumHud.Action.Gallery) ShowGallery();
                else if (action == MuseumHud.Action.Retry) StartLevel(level);
                else if (action == MuseumHud.Action.Next) StartLevel(level + 1);
                else if (action == MuseumHud.Action.Detail) SelectBrush(MuseumHud.Brush.Detail);
                else if (action == MuseumHud.Action.Standard) SelectBrush(MuseumHud.Brush.Standard);
                else if (action == MuseumHud.Action.Wide) SelectBrush(MuseumHud.Brush.Wide);
            }
            hud.End();
        }

        private void SelectBrush(MuseumHud.Brush selected)
        {
            brush = selected;
            brushBlockedUntil = 0f;
            EndStroke();
        }

        private void OnDestroy()
        {
            hud?.Release();
            if (surface != null) Destroy(surface);
            if (material != null) Destroy(material);
            if (debrisMaterial != null) Destroy(debrisMaterial);
            if (debrisTexture != null) Destroy(debrisTexture);
            if (brushSound != null) Destroy(brushSound);
            if (scratchSound != null) Destroy(scratchSound);
        }
    }
}
