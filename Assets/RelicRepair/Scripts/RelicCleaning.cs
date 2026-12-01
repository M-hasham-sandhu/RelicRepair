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
        private MuseumHud hud;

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
            ShowGallery();
        }

        private void ShowGallery()
        {
            mode = ScreenMode.Gallery;
            plaque.enabled = false;
            EndStroke();
        }

        private void StartLevel(int index)
        {
            level = index;
            touched = total = precisionRemaining = 0;
            brushBlockedUntil = 0f;
            brush = MuseumHud.Brush.Standard;
            EndStroke();
            mode = ScreenMode.Workshop;
            plaque.enabled = true;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float u = (x + .5f) / Size * 2 - 1;
                float v = (y + .5f) / Size * 2 - 1;
                eligible[i] = ArtifactCatalog.Contains(Current.Outline, u, v);
                cleared[i] = false;
                precisionOnly[i] = eligible[i] && index >= 2
                    && Mathf.Abs(u - .13f * Mathf.Sin(v * 5f + index)) < .115f;
                if (!eligible[i])
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }
                total++;
                clean[i] = ArtifactCatalog.Finish(Current, u, v);
                byte grit = (byte)(55 + 55 * Mathf.PerlinNoise(x * .13f + level * 9, y * .11f));
                if (precisionOnly[i])
                {
                    precisionRemaining++;
                    bool stripe = (x + y) % 8 < 3;
                    pixels[i] = stripe
                        ? new Color32(164, 204, 218, 255)
                        : new Color32(40, 76, 108, 255);
                }
                else pixels[i] = new Color32(grit, (byte)(grit * .76f), (byte)(grit * .54f), 255);
            }
            Upload();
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
            int steps = hasPrevious
                ? Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(previous, point) / (BrushRadius * .5f)))
                : 1;
            for (int i = 1; i <= steps; i++)
                Stamp(hasPrevious ? Vector2.Lerp(previous, point, (float)i / steps) : point);

            previous = point;
            hasPrevious = true;
            if (touched == before) return;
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
        }
    }
}
