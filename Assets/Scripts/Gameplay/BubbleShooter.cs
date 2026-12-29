using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BubbleShooter3D
{
    /// <summary>
    /// Launcher: membidik dengan mouse, menembak dengan klik kiri, menukar warna dengan klik kanan / Spasi.
    /// Menampilkan garis bidik (dengan prediksi pantulan), bola yang siap tembak, dan bola berikutnya.
    /// </summary>
    public class BubbleShooter : MonoBehaviour
    {
        public GridManager grid;
        public BubbleSpawner spawner;
        public GameManager game;
        public AudioManager audioManager;
        public EffectsManager effects;

        [Header("Tembakan")]
        [Min(5f)] public float shootSpeed = 24f;
        [Range(5f, 40f)] public float minAimAngle = 12f;
        [Range(0, 4)] public int guideBounces = 2;
        public float maxFlightTime = 5f;

        /// <summary>Diatur oleh GameManager: true hanya saat permainan berjalan.</summary>
        public bool CanShoot { get; set; }

        Camera cam;
        Transform pivot;
        LineRenderer guide;
        GameObject ghost;
        Material ghostMaterial;
        bool built;
        bool guideVisible;

        Bubble loaded;
        Bubble preview;
        Bubble flying;
        float flightTime;

        Vector3 launcherPos;
        Vector3 previewPos;
        Vector3 aimDir = Vector3.up;
        float aimAngle = 90f;
        readonly Plane aimPlane = new Plane(Vector3.forward, Vector3.zero);
        readonly List<BubbleColor> colorBuffer = new List<BubbleColor>(Bubble.ColorCount);
        readonly Vector3[] guidePoints = new Vector3[8];

        public Vector3 PreviewPosition { get { EnsureBuilt(); return previewPos; } }

        void Awake()
        {
            if (grid == null) grid = Compat.Find<GridManager>();
            if (spawner == null) spawner = Compat.Find<BubbleSpawner>();
            if (game == null) game = Compat.Find<GameManager>();
            if (audioManager == null) audioManager = Compat.Find<AudioManager>();
            if (effects == null) effects = Compat.Find<EffectsManager>();
        }

        // ------------------------------------------------------------ Pembuatan launcher 3D

        void EnsureBuilt()
        {
            if (built) return;
            built = true;

            launcherPos = grid.LauncherPosition;
            previewPos = grid.NextPreviewPosition;

            Material metal = MaterialFactory.LitColor(new Color(0.78f, 0.82f, 0.95f));
            Material accent = MaterialFactory.LitColor(new Color(0.22f, 0.27f, 0.5f));

            GameObject baseDisc = Compat.Primitive(PrimitiveType.Cylinder, "LauncherBase", transform, accent, false);
            baseDisc.transform.position = launcherPos + new Vector3(0f, 0f, 0.55f);
            baseDisc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            baseDisc.transform.localScale = new Vector3(2.6f, 0.18f, 2.6f);

            GameObject previewDisc = Compat.Primitive(PrimitiveType.Cylinder, "PreviewBase", transform, accent, false);
            previewDisc.transform.position = previewPos + new Vector3(0f, 0f, 0.55f);
            previewDisc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            previewDisc.transform.localScale = new Vector3(1.5f, 0.12f, 1.5f);

            pivot = new GameObject("LauncherPivot").transform;
            pivot.SetParent(transform, false);
            pivot.position = launcherPos;

            GameObject barrel = Compat.Primitive(PrimitiveType.Cylinder, "Barrel", pivot, metal, false);
            barrel.transform.localPosition = new Vector3(0f, 0.85f, 0.5f);
            barrel.transform.localScale = new Vector3(0.55f, 0.85f, 0.55f);

            GameObject tip = Compat.Primitive(PrimitiveType.Sphere, "BarrelTip", pivot, accent, false);
            tip.transform.localPosition = new Vector3(0f, 1.75f, 0.45f);
            tip.transform.localScale = Vector3.one * 0.5f;

            // Garis bidik
            GameObject gl = new GameObject("AimGuide");
            gl.transform.SetParent(transform, false);
            guide = gl.AddComponent<LineRenderer>();
            guide.useWorldSpace = true;
            guide.widthMultiplier = 0.09f;
            guide.numCapVertices = 4;
            guide.numCornerVertices = 2;
            guide.sharedMaterial = MaterialFactory.Unlit(Color.white);
            guide.startColor = new Color(1f, 1f, 1f, 0.7f);
            guide.endColor = new Color(1f, 1f, 1f, 0.15f);
            guide.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            guide.receiveShadows = false;
            guide.enabled = false;

            // "Hantu" bola: menunjukkan sel tempat bola akan menempel
            ghostMaterial = MaterialFactory.Unlit(new Color(1f, 1f, 1f, 0.35f));
            ghost = Compat.Primitive(PrimitiveType.Sphere, "AimGhost", transform, ghostMaterial, false);
            ghost.transform.localScale = Vector3.one * (grid.bubbleDiameter * 0.92f);
            ghost.SetActive(false);
        }

        void OnDestroy()
        {
            if (ghostMaterial != null) Destroy(ghostMaterial);
        }

        // ------------------------------------------------------------ Siklus permainan

        /// <summary>Menyiapkan launcher untuk level baru.</summary>
        public void Prepare(int ammo)
        {
            EnsureBuilt();
            ReleaseHeld();
            if (flying != null)
            {
                flying.Contact = null;
                spawner.Return(flying);
                flying = null;
            }

            aimAngle = 90f;
            aimDir = Vector3.up;

            if (ammo >= 1)
            {
                loaded = NewHeld(launcherPos);
                if (ammo >= 2) preview = NewHeld(previewPos);
            }
        }

        /// <summary>Dipanggil setelah tembakan selesai diproses. ammoLeft = sisa peluru.</summary>
        public void Reload(int ammoLeft)
        {
            EnsureBuilt();
            if (ammoLeft <= 0)
            {
                ReleaseHeld();
                return;
            }

            if (loaded == null)
            {
                if (preview != null)
                {
                    loaded = preview;
                    preview = null;
                    loaded.MoveTo(launcherPos, 0.18f);
                }
                else
                {
                    loaded = NewHeld(launcherPos);
                }
            }

            if (preview == null && ammoLeft >= 2)
                preview = NewHeld(previewPos);

            ValidateColors();
        }

        void ReleaseHeld()
        {
            if (loaded != null) { spawner.Return(loaded); loaded = null; }
            if (preview != null) { spawner.Return(preview); preview = null; }
        }

        Bubble NewHeld(Vector3 pos)
        {
            Bubble b = spawner.Get(RandomPresentColor());
            b.SetHeld(pos);
            b.PlayAppear(0f);
            return b;
        }

        BubbleColor RandomPresentColor()
        {
            int n = grid.FillPresentColors(colorBuffer);
            if (n == 0) return BubbleColor.Red;
            return colorBuffer[Random.Range(0, n)];
        }

        /// <summary>Pastikan bola yang dipegang selalu berwarna yang masih ada di papan.</summary>
        void ValidateColors()
        {
            int n = grid.FillPresentColors(colorBuffer);
            if (n == 0) return;
            if (loaded != null && !colorBuffer.Contains(loaded.ColorId))
                loaded.SetColor(colorBuffer[Random.Range(0, n)]);
            if (preview != null && !colorBuffer.Contains(preview.ColorId))
                preview.SetColor(colorBuffer[Random.Range(0, n)]);
        }

        // ------------------------------------------------------------ Input & bidikan

        void Update()
        {
            EnsureBuilt();

            bool active = CanShoot && flying == null && loaded != null;
            if (active != guideVisible)
            {
                guideVisible = active;
                guide.enabled = active;
                ghost.SetActive(active);
            }
            if (!active) return;

            UpdateAim();
            UpdateGuide();

            if (InputHelper.FirePressed && !PointerOverUI()) Shoot();
            else if (InputHelper.SwapPressed) Swap();
        }

        static bool PointerOverUI()
        {
            EventSystem es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        void UpdateAim()
        {
            if (cam == null) cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(InputHelper.PointerPosition);
                float t;
                if (aimPlane.Raycast(ray, out t))
                {
                    Vector3 d = ray.GetPoint(t) - launcherPos;
                    d.z = 0f;
                    if (d.sqrMagnitude > 0.04f)
                    {
                        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                        float maxAng = 180f - minAimAngle;
                        if (ang <= -90f) ang = maxAng;
                        else if (ang < minAimAngle) ang = minAimAngle;
                        else if (ang > maxAng) ang = maxAng;
                        aimAngle = ang;
                        float rad = ang * Mathf.Deg2Rad;
                        aimDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
                    }
                }
            }
            pivot.rotation = Quaternion.Euler(0f, 0f, aimAngle - 90f);
        }

        void UpdateGuide()
        {
            Vector3 origin = launcherPos;
            Vector3 dir = aimDir;
            float radius = grid.Radius * 0.98f;
            int count = 0;
            guidePoints[count++] = origin;
            Vector3 lastCenter = origin;
            bool endedOnTarget = false;

            for (int i = 0; i <= guideBounces && count < guidePoints.Length - 1; i++)
            {
                RaycastHit hit;
                if (Physics.SphereCast(origin, radius, dir, out hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                {
                    Vector3 center = origin + dir * hit.distance;
                    center.z = 0f;
                    guidePoints[count++] = center;
                    lastCenter = center;

                    Bubble b;
                    if (hit.collider == grid.CeilingCollider ||
                        (hit.collider.TryGetComponent(out b) && b.State == BubbleState.Grid))
                    {
                        endedOnTarget = true;
                        break;
                    }
                    dir = Vector3.Reflect(dir, hit.normal);
                    dir.z = 0f;
                    dir.Normalize();
                    origin = center + hit.normal * 0.01f;
                }
                else
                {
                    guidePoints[count++] = origin + dir * 40f;
                    break;
                }
            }

            guide.positionCount = count;
            guide.SetPositions(guidePoints);

            if (endedOnTarget)
            {
                int r, c;
                if (grid.TryFindSnapCell(lastCenter, out r, out c))
                {
                    ghost.transform.position = grid.CellToWorld(r, c);
                    Color col = Bubble.Palette[(int)loaded.ColorId];
                    col.a = 0.35f;
                    ghostMaterial.color = col;
                    if (!ghost.activeSelf) ghost.SetActive(true);
                    return;
                }
            }
            if (ghost.activeSelf) ghost.SetActive(false);
        }

        // ------------------------------------------------------------ Menembak

        void Shoot()
        {
            if (loaded == null || flying != null || !CanShoot) return;

            flying = loaded;
            loaded = null;
            flightTime = 0f;
            flying.Contact = OnFlyingContact;
            flying.Launch(aimDir, shootSpeed);

            if (audioManager != null) audioManager.PlayShoot();
            if (effects != null) effects.Burst(launcherPos + aimDir * 1.1f, Bubble.Palette[(int)flying.ColorId], 6);
            if (game != null) game.OnShotFired();
        }

        void Swap()
        {
            if (loaded == null || preview == null || flying != null) return;
            BubbleColor tmp = loaded.ColorId;
            loaded.SetColor(preview.ColorId);
            preview.SetColor(tmp);
            loaded.Bump();
            preview.Bump();
            if (audioManager != null) audioManager.PlaySwap();
        }

        void FixedUpdate()
        {
            if (flying == null) return;

            // Jaga kecepatan konstan (pantulan fisika bisa sedikit mengubahnya).
            Vector3 v = Compat.GetVelocity(flying.Body);
            v.z = 0f;
            if (v.sqrMagnitude > 0.0001f)
                Compat.SetVelocity(flying.Body, v.normalized * shootSpeed);

            flightTime += Time.fixedDeltaTime;
            if (flying.transform.position.y + grid.Radius >= grid.topY || flightTime > maxFlightTime)
                Snap(flying);
        }

        void OnFlyingContact(Bubble b, Collider other)
        {
            if (b != flying) return;

            if (other == grid.CeilingCollider)
            {
                Snap(b);
                return;
            }

            Bubble hit;
            if (other.TryGetComponent(out hit) && hit.State == BubbleState.Grid)
            {
                Snap(b);
                return;
            }

            if (audioManager != null) audioManager.PlayBounce(); // memantul di dinding
        }

        void Snap(Bubble b)
        {
            if (b != flying) return;
            flying = null;
            b.Contact = null;
            b.StopFlying();

            int r, c;
            if (!grid.TryFindSnapCell(b.transform.position, out r, out c))
            {
                spawner.Return(b);
                if (game != null) game.OnBubbleSnapped(null);
                return;
            }

            b.PlaceInGrid(r, c, grid.CellToWorld(r, c));
            grid.Set(r, c, b);
            Physics.SyncTransforms();
            b.Bump();

            if (audioManager != null) audioManager.PlayStick();
            if (game != null) game.OnBubbleSnapped(b);
        }
    }
}
