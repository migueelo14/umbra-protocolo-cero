using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static Umbra.EditorTools.BuilderUtil;

namespace Umbra.EditorTools
{
    /// <summary>Materiales, texturas, malla, VFX y prefabs del juego (todo generado por código).</summary>
    public static class UmbraAssets
    {
        public const string PlayerPrefab = "Assets/Prefabs/Player.prefab";
        public const string ShooterPrefab = "Assets/Prefabs/Enemy1_Tirador.prefab";
        public const string ChaserPrefab = "Assets/Prefabs/Enemy2_Corredor.prefab";
        public const string BossPrefab = "Assets/Prefabs/Boss_NucleoMutado.prefab";
        public const string BulletPlayerPrefab = "Assets/Prefabs/BalaPlayer.prefab";
        public const string BulletEnemyPrefab = "Assets/Prefabs/BalaEnemigo.prefab";
        public const string BulletBossPrefab = "Assets/Prefabs/BalaBoss.prefab";
        public const string HealthPickupPrefab = "Assets/Prefabs/Pickup_Vida.prefab";
        public const string AmmoPickupPrefab = "Assets/Prefabs/Pickup_Municion.prefab";

        public const string VfxMuzzle = "Assets/VFX/VFX_MuzzleFlash.prefab";
        public const string VfxSpark = "Assets/VFX/VFX_ImpactSpark.prefab";
        public const string VfxToxic = "Assets/VFX/VFX_ImpactToxic.prefab";
        public const string VfxEnemyDeath = "Assets/VFX/VFX_EnemyDeath.prefab";
        public const string VfxSpawn = "Assets/VFX/VFX_Spawn.prefab";
        public const string VfxBossPhase = "Assets/VFX/VFX_BossPhase.prefab";
        public const string VfxBossDeath = "Assets/VFX/VFX_BossDeath.prefab";

        public const string GridTexture = "Assets/Textures/T_GreyboxGrid.png";
        public const string IconTexture = "Assets/Textures/Icon_UMBRA.png";
        public const string CircleSprite = "Assets/UI/UI_Circle.png";
        public const string PanelSprite = "Assets/UI/UI_Panel.png";
        public const string OctahedronMesh = "Assets/Models/Mesh_NucleoOctaedro.asset";
        public const string FontAsset = "Assets/Fonts/UMBRA_Font SDF.asset";
        /// <summary>Roboto Mono Bold (Apache 2.0): cifras del HUD y de los récords, todas del mismo ancho.</summary>
        public const string NumberFontFile = "Assets/Fonts/RobotoMono-Bold.ttf";
        public const string NumberFontAsset = "Assets/Fonts/UMBRA_Numeros SDF.asset";

        // ================================================================ materiales

        public sealed class Mats
        {
            public readonly Material FloorCold, FloorRed, WallCold, WallRed, WallLow, Crate, Hazard, Metal,
                GlassCyan, GlassRed, PanelCyan, PanelRed, SignYellow, ExitGreen, Gate,
                PlayerBody, PlayerVisor, PlayerGun, Cursor,
                ShooterBody, ShooterGlow, InfectedBody, InfectedSkin,
                BossFlesh, BossCore, BossPhase2,
                BulletPlayer, BulletEnemy, BulletBoss,
                PickupWhite, PickupCross, PickupAmmo, PickupStripe,
                PSpark, PFlesh, PToxic, PFire, PSpawn;

            public Mats()
            {
                var grid = EnsureGridTexture();
                FloorCold = Lit("M_Floor_Cold", new Color(0.28f, 0.32f, 0.36f), 0.2f, grid, new Vector2(30, 12));
                FloorRed = Lit("M_Floor_Red", new Color(0.30f, 0.18f, 0.17f), 0.25f, grid, new Vector2(37, 13));
                WallCold = Lit("M_Wall_Cold", new Color(0.33f, 0.39f, 0.45f), 0.3f);
                WallRed = Lit("M_Wall_Red", new Color(0.30f, 0.20f, 0.20f), 0.3f);
                WallLow = Lit("M_Wall_Low", new Color(0.24f, 0.26f, 0.28f), 0.3f);
                Crate = Lit("M_Crate", new Color(0.42f, 0.36f, 0.27f), 0.2f);
                Hazard = Lit("M_Hazard_Amber", new Color(0.85f, 0.55f, 0.08f), 0.3f);
                Metal = Lit("M_Metal", new Color(0.22f, 0.23f, 0.25f), 0.6f);
                GlassCyan = Lit("M_Glass_Cyan", new Color(0.1f, 0.5f, 0.6f), 0.9f, emission: new Color(0.05f, 0.6f, 0.8f));
                GlassRed = Lit("M_Glass_Red", new Color(0.6f, 0.08f, 0.05f), 0.9f, emission: new Color(1.6f, 0.15f, 0.05f));
                PanelCyan = Lit("M_Panel_Cyan", new Color(0.1f, 0.6f, 0.8f), 0.5f, emission: new Color(0.1f, 0.9f, 1.3f));
                PanelRed = Lit("M_Panel_Red", new Color(0.8f, 0.1f, 0.05f), 0.5f, emission: new Color(1.4f, 0.1f, 0.05f));
                SignYellow = Lit("M_Sign_Yellow", new Color(0.9f, 0.75f, 0.1f), 0.3f, emission: new Color(0.6f, 0.45f, 0.02f));
                ExitGreen = Lit("M_Exit_Green", new Color(0.1f, 0.8f, 0.3f), 0.4f, emission: new Color(0.1f, 1.4f, 0.4f));
                Gate = Lit("M_Gate", new Color(0.18f, 0.12f, 0.12f), 0.6f, emission: new Color(0.35f, 0.02f, 0.02f));
                PlayerBody = Lit("M_Player_Body", new Color(0.86f, 0.88f, 0.90f), 0.4f);
                PlayerVisor = Lit("M_Player_Visor", new Color(0.15f, 0.85f, 1.0f), 0.8f, emission: new Color(0.1f, 0.9f, 1.2f));
                PlayerGun = Lit("M_Player_GunPlaceholder", new Color(0.12f, 0.12f, 0.13f), 0.5f);
                Cursor = Unlit("M_AimCursor", new Color(1.0f, 0.65f, 0.1f));
                ShooterBody = Lit("M_Tirador_Body", new Color(0.32f, 0.26f, 0.38f), 0.3f);
                ShooterGlow = Lit("M_Tirador_Glow", new Color(0.4f, 1f, 0.2f), 0.5f, emission: new Color(0.5f, 1.6f, 0.2f));
                InfectedBody = Lit("M_Infected_Body", new Color(0.30f, 0.38f, 0.26f), 0.15f);
                InfectedSkin = Lit("M_Infected_Skin", new Color(0.58f, 0.55f, 0.43f), 0.25f);
                BossFlesh = Lit("M_Boss_Flesh", new Color(0.35f, 0.12f, 0.14f), 0.55f, emission: new Color(0.08f, 0.0f, 0.01f));
                BossCore = Lit("M_Boss_Core", new Color(1f, 0.55f, 0.1f), 0.8f, emission: new Color(2.2f, 0.9f, 0.1f));
                BossPhase2 = Lit("M_Boss_Fase2", new Color(0.75f, 0.05f, 0.05f), 0.7f, emission: new Color(1.4f, 0.05f, 0.03f));
                BulletPlayer = Unlit("M_Bala_Player", new Color(1f, 0.9f, 0.45f));
                BulletEnemy = Unlit("M_Bala_Enemigo", new Color(0.55f, 1f, 0.2f));
                BulletBoss = Unlit("M_Bala_Boss", new Color(1f, 0.35f, 0.1f));
                PickupWhite = Lit("M_Pickup_Blanco", new Color(0.92f, 0.92f, 0.9f), 0.4f);
                PickupCross = Lit("M_Pickup_Cruz", new Color(0.9f, 0.1f, 0.1f), 0.4f, emission: new Color(1.2f, 0.1f, 0.1f));
                PickupAmmo = Lit("M_Pickup_Municion", new Color(0.32f, 0.36f, 0.2f), 0.3f);
                PickupStripe = Lit("M_Pickup_Franja", new Color(1f, 0.8f, 0.1f), 0.4f, emission: new Color(1f, 0.7f, 0.05f));
                PSpark = Particle("M_VFX_Spark", new Color(1f, 0.75f, 0.3f));
                PFlesh = Particle("M_VFX_Flesh", new Color(0.45f, 0.07f, 0.05f));
                PToxic = Particle("M_VFX_Toxic", new Color(0.5f, 1f, 0.2f));
                PFire = Particle("M_VFX_Fire", new Color(1f, 0.4f, 0.08f));
                PSpawn = Particle("M_VFX_Spawn", new Color(0.3f, 0.9f, 1f));
                AssetDatabase.SaveAssets();
            }

            private static Material Get(string name, string shaderName)
            {
                string path = $"Assets/Materials/{name}.mat";
                Shader shader = Shader.Find(shaderName);
                if (shader == null) throw new System.Exception($"No se encuentra el shader '{shaderName}'");
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                return mat;
            }

            private static Material Lit(string name, Color color, float smoothness, Texture2D map = null, Vector2? tiling = null, Color? emission = null)
            {
                var mat = Get(name, "Universal Render Pipeline/Lit");
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", 0f);
                mat.SetTexture("_BaseMap", map);
                mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
                if (emission.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    mat.SetColor("_EmissionColor", emission.Value);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                }
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                return mat;
            }

            private static Material Unlit(string name, Color color)
            {
                var mat = Get(name, "Universal Render Pipeline/Unlit");
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            private static Material Particle(string name, Color color)
            {
                var mat = Get(name, "Universal Render Pipeline/Particles/Unlit");
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }
        }

        // ================================================================ texturas, sprites, malla, fuente

        private static Texture2D EnsureGridTexture()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GridTexture);
            if (tex != null) return tex;
            WritePng(GridTexture, 128, (x, y) =>
            {
                bool line = x < 3 || y < 3;
                bool mid = x == 64 || y == 64;
                float v = line ? 0.59f : mid ? 0.8f : 0.88f;
                return new Color(v, v, v, 1f);
            });
            var importer = (TextureImporter)AssetImporter.GetAtPath(GridTexture);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(GridTexture);
        }

        /// <summary>Icono del juego: el «ojo» del Núcleo Mutado sobre fondo oscuro.</summary>
        public static Texture2D EnsureIcon()
        {
            if (!File.Exists(IconTexture))
            {
                const int size = 512;
                WritePng(IconTexture, size, (x, y) =>
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    Color bg = Color.Lerp(new Color(0.09f, 0.03f, 0.04f), new Color(0.02f, 0.02f, 0.03f), r);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.05f, 2f));
                    float glow = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.16f, 2f)) * 0.5f;
                    Color c = bg + new Color(0.9f, 0.08f, 0.05f) * (ring + glow);
                    float eye = (u * u) / 0.5f + (v * v) / 0.12f; // elipse horizontal
                    if (eye < 1f)
                    {
                        Color iris = Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(0.9f, 0.25f, 0.05f), Mathf.Sqrt(eye));
                        float pupil = Mathf.Abs(u) / 0.07f + (v * v) / 0.1f;
                        c = pupil < 1f ? new Color(0.03f, 0.0f, 0.0f) : iris;
                    }
                    c.a = 1f;
                    return c;
                });
                var importer = (TextureImporter)AssetImporter.GetAtPath(IconTexture);
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconTexture);
        }

        public static void EnsureUiSprites()
        {
            if (!File.Exists(CircleSprite))
            {
                WritePng(CircleSprite, 256, (x, y) =>
                {
                    float u = (x + 0.5f) / 128f - 1f, v = (y + 0.5f) / 128f - 1f;
                    float a = Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 64f);
                    return new Color(1f, 1f, 1f, a);
                });
                MakeSprite(CircleSprite, Vector4.zero);
            }
            if (!File.Exists(PanelSprite))
            {
                const int s = 64, rad = 16;
                WritePng(PanelSprite, s, (x, y) =>
                {
                    float cx = Mathf.Clamp(x + 0.5f, rad, s - rad), cy = Mathf.Clamp(y + 0.5f, rad, s - rad);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    return new Color(1f, 1f, 1f, Mathf.Clamp01(rad - d));
                });
                MakeSprite(PanelSprite, new Vector4(rad, rad, rad, rad));
            }
        }

        private static void MakeSprite(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        private static void WritePng(string path, int size, System.Func<int, int, Color> pixel)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = pixel(x, y);
            t.SetPixels(px);
            t.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
        }

        /// <summary>Octaedro low-poly (núcleo del Boss). Malla propia guardada en Assets/Models.</summary>
        public static Mesh EnsureOctahedron()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(OctahedronMesh);
            if (mesh != null) return mesh;
            Vector3[] p = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            int[][] faces =
            {
                new[] { 0, 4, 3 }, new[] { 0, 3, 5 }, new[] { 0, 5, 2 }, new[] { 0, 2, 4 },
                new[] { 1, 3, 4 }, new[] { 1, 5, 3 }, new[] { 1, 2, 5 }, new[] { 1, 4, 2 },
            };
            var verts = new Vector3[24];
            var tris = new int[24];
            for (int f = 0; f < 8; f++)
                for (int k = 0; k < 3; k++)
                {
                    verts[f * 3 + k] = p[faces[f][k]] * 0.5f;
                    tris[f * 3 + k] = f * 3 + k;
                }
            mesh = new Mesh { name = "Mesh_NucleoOctaedro", vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, OctahedronMesh);
            return mesh;
        }

        /// <summary>Copia la fuente SDF de TMP a Assets/Fonts para usarla en todo el juego.</summary>
        public static TMPro.TMP_FontAsset EnsureFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(FontAsset);
            if (font != null) return font;
            if (!AssetDatabase.CopyAsset(UmbraSetup.TmpDefaultFont, FontAsset))
                throw new System.Exception("[UMBRA] No se pudo copiar la fuente TMP (¿faltan TMP Essentials?)");
            AssetDatabase.ImportAsset(FontAsset);
            return AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(FontAsset);
        }

        /// <summary>Crea la fuente SDF estática de las cifras a partir de RobotoMono-Bold.ttf.</summary>
        public static TMPro.TMP_FontAsset EnsureNumberFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(NumberFontAsset);
            if (existing != null) return existing;
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(NumberFontFile);
            if (ttf == null) throw new System.Exception("[UMBRA] Falta " + NumberFontFile);
            var fa = TMPro.TMP_FontAsset.CreateFontAsset(ttf, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                TMPro.AtlasPopulationMode.Dynamic, false);
            fa.name = "UMBRA_Numeros SDF";
            string chars = "";
            for (char ch = ' '; ch <= '~'; ch++) chars += ch;
            chars += "ÁÉÍÓÚÜÑáéíóúüñ¿¡·×«»%–—";
            fa.TryAddCharacters(chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[UMBRA] Roboto Mono sin: " + missing);
            fa.atlasPopulationMode = TMPro.AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(fa, NumberFontAsset);
            fa.material.name = fa.name + " Material";
            fa.atlasTexture.name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(NumberFontAsset);
            return AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(NumberFontAsset);
        }

        // ================================================================ VFX

        public static void BuildVfx(Mats m)
        {
            Burst(VfxMuzzle, m.PSpark, new Color(1f, 0.85f, 0.4f), 8, new Vector2(2f, 5f), new Vector2(0.12f, 0.25f), new Vector2(0.04f, 0.09f), 0f, 22f, 0f);
            Burst(VfxSpark, m.PSpark, new Color(1f, 0.8f, 0.35f), 10, new Vector2(3f, 7f), new Vector2(0.04f, 0.09f), new Vector2(0.1f, 0.25f), 1.5f, 45f, 0f);
            Burst(VfxToxic, m.PToxic, new Color(0.55f, 1f, 0.25f), 10, new Vector2(2f, 5f), new Vector2(0.06f, 0.12f), new Vector2(0.15f, 0.3f), 1f, 50f, 0f);
            Burst(VfxEnemyDeath, m.PFlesh, new Color(0.5f, 0.08f, 0.06f), 26, new Vector2(2f, 6f), new Vector2(0.1f, 0.25f), new Vector2(0.3f, 0.6f), 2.5f, 80f, 0f);
            Burst(VfxSpawn, m.PSpawn, new Color(0.35f, 0.9f, 1f), 24, new Vector2(1.5f, 4f), new Vector2(0.08f, 0.16f), new Vector2(0.4f, 0.8f), -0.3f, 15f, -90f);
            Burst(VfxBossPhase, m.PFire, new Color(1f, 0.15f, 0.05f), 70, new Vector2(6f, 12f), new Vector2(0.15f, 0.35f), new Vector2(0.4f, 0.8f), 0.5f, 90f, 0f, sphere: true);
            Burst(VfxBossDeath, m.PFire, new Color(1f, 0.45f, 0.1f), 140, new Vector2(4f, 14f), new Vector2(0.2f, 0.6f), new Vector2(0.6f, 1.6f), 0.8f, 90f, 0f, sphere: true);
        }

        private static void Burst(string path, Material mat, Color color, int count, Vector2 speed, Vector2 size, Vector2 life,
            float gravity, float cone, float pitch, bool sphere = false)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = life.y + 0.05f;
            main.loop = false;
            main.playOnAwake = true;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count * 2;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = sphere ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = sphere ? 0.5f : 0.05f;
            shape.rotation = new Vector3(pitch, 0f, 0f);
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            SavePrefab(go, path);
        }

        // ================================================================ prefabs

        public static void BuildPrefabs(Mats m, Mesh octahedron)
        {
            BuildBullet(BulletPlayerPrefab, "BalaPlayer", GameLayers.PlayerBullet, m.BulletPlayer, 0.15f, new Vector3(0.12f, 0.25f, 0.12f), true, 1.6f, VfxSpark, "sfx_impact_environment");
            BuildBullet(BulletEnemyPrefab, "BalaEnemigo", GameLayers.EnemyBullet, m.BulletEnemy, 0.2f, Vector3.one * 0.36f, false, 3f, VfxToxic, "sfx_impact_environment");
            BuildBullet(BulletBossPrefab, "BalaBoss", GameLayers.EnemyBullet, m.BulletBoss, 0.28f, Vector3.one * 0.5f, false, 4f, VfxSpark, "sfx_impact_environment");
            BuildPickups(m);
            BuildPlayer(m);
            BuildShooter(m);
            BuildChaser(m);
            BuildBoss(m, octahedron);
        }

        private static void BuildBullet(string path, string name, int layer, Material mat, float radius, Vector3 visualScale, bool elongated,
            float lifetime, string impactVfx, string impactSfx)
        {
            var root = new GameObject(name) { layer = layer };
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius;
            var visual = Prim(elongated ? PrimitiveType.Capsule : PrimitiveType.Sphere, "Visual", root.transform, Vector3.zero, visualScale, mat, layer,
                euler: elongated ? new Vector3(90f, 0f, 0f) : (Vector3?)null);
            visual.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var p = root.AddComponent<Projectile>();
            Float(p, "lifetime", lifetime);
            Ref(p, "impactVfx", LoadPrefab(impactVfx));
            Ref(p, "impactSfx", Sfx(impactSfx));
            SavePrefab(root, path);
        }

        private static void BuildPickups(Mats m)
        {
            // Vida: botiquín blanco con cruz roja.
            var hp = new GameObject("Pickup_Vida") { layer = GameLayers.Pickup };
            var hpCol = hp.AddComponent<BoxCollider>();
            hpCol.isTrigger = true;
            hpCol.center = new Vector3(0f, 0.7f, 0f);
            hpCol.size = new Vector3(1.2f, 1.4f, 1.2f);
            var hpVis = Empty("Visual", hp.transform, new Vector3(0f, 0.6f, 0f));
            Prim(PrimitiveType.Cube, "Caja", hpVis, Vector3.zero, new Vector3(0.6f, 0.45f, 0.45f), m.PickupWhite);
            Prim(PrimitiveType.Cube, "CruzV", hpVis, Vector3.zero, new Vector3(0.14f, 0.34f, 0.47f), m.PickupCross);
            Prim(PrimitiveType.Cube, "CruzH", hpVis, Vector3.zero, new Vector3(0.34f, 0.14f, 0.47f), m.PickupCross);
            var hpPick = hp.AddComponent<PickupHealth>();
            Int(hpPick, "amount", 25);
            Ref(hpPick, "pickupSfx", Sfx("sfx_pickup_health"));
            Ref(hpPick, "visual", hpVis);
            SavePrefab(hp, HealthPickupPrefab);

            // Munición: caja verde oliva con franja amarilla y balas.
            var am = new GameObject("Pickup_Municion") { layer = GameLayers.Pickup };
            var amCol = am.AddComponent<BoxCollider>();
            amCol.isTrigger = true;
            amCol.center = new Vector3(0f, 0.7f, 0f);
            amCol.size = new Vector3(1.2f, 1.4f, 1.2f);
            var amVis = Empty("Visual", am.transform, new Vector3(0f, 0.55f, 0f));
            Prim(PrimitiveType.Cube, "Caja", amVis, Vector3.zero, new Vector3(0.7f, 0.4f, 0.45f), m.PickupAmmo);
            Prim(PrimitiveType.Cube, "Franja", amVis, Vector3.zero, new Vector3(0.72f, 0.08f, 0.47f), m.PickupStripe);
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Capsule, $"Bala{i}", amVis, new Vector3(-0.2f + i * 0.2f, 0.32f, 0f), new Vector3(0.1f, 0.14f, 0.1f), m.PickupStripe);
            var amPick = am.AddComponent<PickupAmmo>();
            Int(amPick, "amount", 18);
            Ref(amPick, "pickupSfx", Sfx("sfx_pickup_ammo"));
            Ref(amPick, "visual", amVis);
            SavePrefab(am, AmmoPickupPrefab);
        }

        private static void BuildPlayer(Mats m)
        {
            var root = new GameObject("Player") { layer = GameLayers.Player };
            root.tag = "Player";
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.35f;

            var visual = Empty("Visual", root.transform, Vector3.zero);
            Prim(PrimitiveType.Capsule, "Cuerpo", visual, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), m.PlayerBody, GameLayers.Player);
            var visorGo = Prim(PrimitiveType.Cube, "Visor", visual, new Vector3(0f, 1.45f, 0.28f), new Vector3(0.45f, 0.14f, 0.14f), m.PlayerVisor, GameLayers.Player);
            Ref(root.AddComponent<VeteranVisor>(), "visor", visorGo.GetComponent<Renderer>());
            Prim(PrimitiveType.Cube, "Mochila", visual, new Vector3(0f, 1.05f, -0.32f), new Vector3(0.5f, 0.6f, 0.25f), m.PlayerGun, GameLayers.Player);
            Prim(PrimitiveType.Cube, "Pistola", visual, new Vector3(0.28f, 1.1f, 0.45f), new Vector3(0.12f, 0.16f, 0.6f), m.PlayerGun, GameLayers.Player);
            var muzzle = Empty("Muzzle", visual, new Vector3(0.28f, 1.1f, 0.8f));

            var cursor = Prim(PrimitiveType.Cylinder, "AimCursor", root.transform, Vector3.zero, new Vector3(0.45f, 0.005f, 0.45f), m.Cursor);
            cursor.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var flash = root.AddComponent<HitFlash>();
            Refs(flash, "renderers", visual.GetComponentsInChildren<Renderer>());

            var controller = root.AddComponent<PlayerController>();
            Ref(controller, "visual", visual);
            Ref(controller, "aimCursor", cursor.transform);
            Vec3(controller, "initialFacing", new Vector3(1f, 0f, 0f));
            Ref(controller, "jumpSfx", Sfx("sfx_jump"));

            var weapon = root.AddComponent<PlayerWeapon>();
            Ref(weapon, "bulletPrefab", LoadPrefab<Projectile>(BulletPlayerPrefab));
            Ref(weapon, "muzzle", muzzle);
            Ref(weapon, "controller", controller);
            Ref(weapon, "muzzleFlashPrefab", LoadPrefab(VfxMuzzle));
            Ref(weapon, "shotSfx", Sfx("sfx_pistol_shot"));
            Ref(weapon, "dryFireSfx", Sfx("sfx_dry_fire"));
            Ref(weapon, "reloadSfx", Sfx("sfx_reload_start"));
            Ref(weapon, "reloadEndSfx", Sfx("sfx_reload_end"));

            var health = root.AddComponent<PlayerHealth>();
            Ref(health, "controller", controller);
            Ref(health, "weapon", weapon);
            Ref(health, "hitFlash", flash);
            Ref(health, "visual", visual);
            Ref(health, "hurtSfx", Sfx("sfx_player_hurt"));
            Ref(health, "deathSfx", Sfx("sfx_player_death"));

            SavePrefab(root, PlayerPrefab);
        }

        /// <summary>Raíz común de enemigo: NavMeshAgent, Rigidbody cinemático, cápsula, vida y zona de contacto.</summary>
        private static (GameObject root, Transform visual, EnemyHealth health, HitFlash flash) EnemyBase(string name, float speed, int hp, int contactDamage,
            string hurtSfx, string deathSfx, float dropChance)
        {
            var root = new GameObject(name) { layer = GameLayers.Enemy };
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.speed = speed;
            agent.acceleration = 14f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 0.2f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.4f;

            var visual = Empty("Visual", root.transform, Vector3.zero);
            var flash = root.AddComponent<HitFlash>();
            var health = root.AddComponent<EnemyHealth>();
            Int(health, "maxHealth", hp);
            Ref(health, "hitFlash", flash);
            Ref(health, "deathVfx", LoadPrefab(VfxEnemyDeath));
            Refs(health, "dropPrefabs", LoadPrefab(HealthPickupPrefab), LoadPrefab(AmmoPickupPrefab), LoadPrefab(AmmoPickupPrefab));
            Float(health, "dropChance", dropChance);
            Ref(health, "hurtSfx", Sfx(hurtSfx));
            Ref(health, "deathSfx", Sfx(deathSfx));

            var zone = new GameObject("ContactZone") { layer = GameLayers.Enemy };
            zone.transform.SetParent(root.transform, false);
            var zc = zone.AddComponent<SphereCollider>();
            zc.isTrigger = true;
            zc.center = new Vector3(0f, 0.9f, 0f);
            zc.radius = 0.72f;
            var contact = zone.AddComponent<ContactDamage>();
            Int(contact, "damage", contactDamage);
            Ref(contact, "owner", health);
            return (root, visual, health, flash);
        }

        private static void BuildShooter(Mats m)
        {
            var (root, visual, health, flash) = EnemyBase("Enemy1_Tirador", 2.6f, 30, 8, "sfx_impact_flesh", "sfx_infected_death", 0.4f);
            Prim(PrimitiveType.Capsule, "Cuerpo", visual, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.85f, 0.75f), m.ShooterBody, GameLayers.Enemy);
            Prim(PrimitiveType.Sphere, "Cabeza", visual, new Vector3(0f, 1.62f, 0.05f), Vector3.one * 0.45f, m.ShooterBody, GameLayers.Enemy);
            Prim(PrimitiveType.Cube, "Ojo", visual, new Vector3(0f, 1.64f, 0.24f), new Vector3(0.3f, 0.08f, 0.06f), m.ShooterGlow, GameLayers.Enemy);
            Prim(PrimitiveType.Cylinder, "Canon", visual, new Vector3(0.32f, 1.1f, 0.4f), new Vector3(0.18f, 0.35f, 0.18f), m.ShooterGlow, GameLayers.Enemy, euler: new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cube, "Hombrera", visual, new Vector3(0.32f, 1.35f, 0f), new Vector3(0.3f, 0.2f, 0.4f), m.Metal, GameLayers.Enemy);
            var muzzle = Empty("Muzzle", visual, new Vector3(0.32f, 1.1f, 0.85f));
            Refs(flash, "renderers", visual.GetComponentsInChildren<Renderer>());

            var shooter = root.AddComponent<EnemyShooter>();
            Ref(shooter, "health", health);
            Ref(shooter, "hitFlash", flash);
            Ref(shooter, "bulletPrefab", LoadPrefab<Projectile>(BulletEnemyPrefab));
            Ref(shooter, "muzzle", muzzle);
            Ref(shooter, "shotSfx", Sfx("sfx_enemy_shot"));
            Ref(shooter, "telegraphSfx", Sfx("sfx_infected_windup"));
            SavePrefab(root, ShooterPrefab);
        }

        private static void BuildChaser(Mats m)
        {
            var (root, visual, health, flash) = EnemyBase("Enemy2_Corredor", 3.6f, 20, 12, "sfx_impact_flesh", "sfx_infected_death", 0.3f);
            Prim(PrimitiveType.Capsule, "Cuerpo", visual, new Vector3(0f, 0.85f, 0.1f), new Vector3(0.7f, 0.8f, 0.6f), m.InfectedBody, GameLayers.Enemy, euler: new Vector3(20f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Cabeza", visual, new Vector3(0f, 1.45f, 0.42f), Vector3.one * 0.42f, m.InfectedSkin, GameLayers.Enemy);
            Prim(PrimitiveType.Capsule, "BrazoI", visual, new Vector3(-0.38f, 1.05f, 0.45f), new Vector3(0.16f, 0.4f, 0.16f), m.InfectedSkin, GameLayers.Enemy, euler: new Vector3(75f, 0f, 0f));
            Prim(PrimitiveType.Capsule, "BrazoD", visual, new Vector3(0.38f, 1.05f, 0.45f), new Vector3(0.16f, 0.4f, 0.16f), m.InfectedSkin, GameLayers.Enemy, euler: new Vector3(75f, 0f, 0f));
            Refs(flash, "renderers", visual.GetComponentsInChildren<Renderer>());

            var chaser = root.AddComponent<EnemyChaser>();
            Ref(chaser, "health", health);
            Float(chaser, "speed", 3.6f);
            SavePrefab(root, ChaserPrefab);
        }

        private static void BuildBoss(Mats m, Mesh octahedron)
        {
            var root = new GameObject("Boss") { layer = GameLayers.Enemy };
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 2.4f, 0f);
            capsule.height = 4.8f;
            capsule.radius = 1.6f;

            var visual = Empty("Visual", root.transform, Vector3.zero);
            var flesh = new System.Collections.Generic.List<Renderer>
            {
                Prim(PrimitiveType.Capsule, "Cuerpo", visual, new Vector3(0f, 2.4f, 0f), new Vector3(3.2f, 2.4f, 3.2f), m.BossFlesh, GameLayers.Enemy).GetComponent<Renderer>(),
                Prim(PrimitiveType.Sphere, "Tumor1", visual, new Vector3(1.2f, 3.4f, 0.5f), Vector3.one * 1.4f, m.BossFlesh, GameLayers.Enemy).GetComponent<Renderer>(),
                Prim(PrimitiveType.Sphere, "Tumor2", visual, new Vector3(-1.3f, 2.8f, -0.4f), Vector3.one * 1.6f, m.BossFlesh, GameLayers.Enemy).GetComponent<Renderer>(),
                Prim(PrimitiveType.Sphere, "Tumor3", visual, new Vector3(0.4f, 4.4f, -0.6f), Vector3.one * 1.1f, m.BossFlesh, GameLayers.Enemy).GetComponent<Renderer>(),
                Prim(PrimitiveType.Sphere, "Tumor4", visual, new Vector3(-0.8f, 1.2f, 1.1f), Vector3.one * 1.0f, m.BossFlesh, GameLayers.Enemy).GetComponent<Renderer>(),
            };
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                flesh.Add(Prim(PrimitiveType.Capsule, $"Tentaculo{i}", visual, dir * 1.7f + Vector3.up * 0.5f, new Vector3(0.35f, 0.9f, 0.35f), m.BossFlesh, GameLayers.Enemy,
                    euler: new Vector3(55f, a, 0f)).GetComponent<Renderer>());
            }
            var core = new GameObject("Nucleo") { layer = GameLayers.Enemy };
            core.transform.SetParent(visual, false);
            core.transform.localPosition = new Vector3(0f, 2.6f, 1.5f);
            core.transform.localScale = Vector3.one * 1.3f;
            core.AddComponent<MeshFilter>().sharedMesh = octahedron;
            core.AddComponent<MeshRenderer>().sharedMaterial = m.BossCore;
            var light = new GameObject("LuzNucleo").AddComponent<Light>();
            light.transform.SetParent(visual, false);
            light.transform.localPosition = new Vector3(0f, 2.6f, 2.4f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.5f, 0.15f);
            light.range = 7f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;
            var muzzle = Empty("Muzzle", visual, new Vector3(0f, 1.1f, 1.6f));

            var flash = root.AddComponent<HitFlash>();
            Refs(flash, "renderers", visual.GetComponentsInChildren<Renderer>());

            var health = root.AddComponent<EnemyHealth>();
            Int(health, "maxHealth", 400);
            Ref(health, "hitFlash", flash);
            Bool(health, "destroyOnDeath", false);
            Ref(health, "deathVfx", LoadPrefab(VfxBossDeath));
            Float(health, "dropChance", 0f);
            Ref(health, "hurtSfx", Sfx("sfx_boss_hurt"));
            Ref(health, "deathSfx", Sfx("sfx_boss_death"));

            var zone = new GameObject("ContactZone") { layer = GameLayers.Enemy };
            zone.transform.SetParent(root.transform, false);
            var zc = zone.AddComponent<SphereCollider>();
            zc.isTrigger = true;
            zc.center = new Vector3(0f, 1.2f, 0f);
            zc.radius = 2.1f;
            var contact = zone.AddComponent<ContactDamage>();
            Int(contact, "damage", 15);
            Ref(contact, "owner", health);

            var boss = root.AddComponent<BossController>();
            Ref(boss, "health", health);
            Ref(boss, "visual", visual);
            Ref(boss, "muzzle", muzzle);
            Ref(boss, "bulletPrefab", LoadPrefab<Projectile>(BulletBossPrefab));
            Ref(boss, "contact", contact);
            Ref(boss, "hitFlash", flash);
            Refs(boss, "phaseRenderers", flesh.ToArray());
            Ref(boss, "phase2Material", m.BossPhase2);
            Ref(boss, "phaseVfx", LoadPrefab(VfxBossPhase));
            Ref(boss, "roarSfx", Sfx("sfx_boss_roar"));
            Ref(boss, "fanSfx", Sfx("sfx_boss_fan"));
            Ref(boss, "chargeWarnSfx", Sfx("sfx_boss_charge_warn"));
            Ref(boss, "chargeSfx", Sfx("sfx_boss_charge"));
            Ref(boss, "ringSfx", Sfx("sfx_boss_ring"));
            Ref(boss, "phaseSfx", Sfx("sfx_boss_phase"));
            SavePrefab(root, BossPrefab);
        }
    }
}
