// Fsh - starts everything automatically in any scene that has an OVRCameraRig. No setup in the scene needed.
using UnityEngine;

namespace Fsh
{
    public static class FshBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            FshSettings.Load();
            var rig = Object.FindObjectOfType<OVRCameraRig>();
            if (!rig) { Debug.LogError("[Fsh] Add an OVRCameraRig to the scene (Meta > Tools > Building Blocks > Camera Rig)."); return; }

            Transform head = rig.centerEyeAnchor;
            rig.centerEyeAnchor.GetComponent<Camera>().backgroundColor = new Color(0.02f, 0.02f, 0.05f);
            rig.centerEyeAnchor.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;

            BuildRoom();
            var cam = FshCam.Create(head);
            var ui = new GameObject("FshUI", typeof(RectTransform)).AddComponent<FshUI>();
            ui.Init(head, cam);
            ApplyLocal();
        }

        /// Settings that apply inside Fsh itself (so you can preview them).
        public static void ApplyLocal()
        {
            var p = FshSettings.Current;
            try { OVRPlugin.systemDisplayFrequency = p.refreshRate; } catch { }
            try
            {
                OVRManager.foveatedRenderingLevel = (OVRManager.FoveatedRenderingLevel)Mathf.Clamp(p.foveation, 0, 3);
                OVRManager.useDynamicFoveatedRendering = p.dynamicFoveation;
            }
            catch { }
            // Sharpening field name changed between Meta SDK versions, so set it only if it exists.
            var mgr = OVRManager.instance;
            if (mgr)
            {
                var f = typeof(OVRManager).GetField("sharpenType");
                if (f != null) f.SetValue(mgr, System.Enum.ToObject(f.FieldType, p.sharpen ? 2 : 0));
            }
        }

        // Neon grid floor + a few pillars so the camera modes have something to show.
        static void BuildRoom()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "FshFloor"; floor.transform.localScale = Vector3.one * 4;
            Glow(floor, GridTex(), new Color(1, 1, 1));
            floor.GetComponent<Renderer>().material.mainTextureScale = new Vector2(40, 40);

            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.transform.position = new Vector3(Mathf.Cos(a) * 4, 1.5f, Mathf.Sin(a) * 4);
                pillar.transform.localScale = new Vector3(0.12f, 3, 0.12f);
                Glow(pillar, null, i % 2 == 0 ? new Color(0, 1, 0.85f) : new Color(1, 0.1f, 0.85f));
            }
        }

        // Uses the primitive's built-in material (always included in builds) and makes it glow.
        static void Glow(GameObject go, Texture t, Color c)
        {
            var r = go.GetComponent<Renderer>();
            var m = r.material;
            if (t) { m.mainTexture = t; m.SetTexture("_EmissionMap", t); }
            m.color = c;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
        }

        static Texture2D GridTex()
        {
            var tex = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 64; x++)
                for (int y = 0; y < 64; y++)
                    tex.SetPixel(x, y, x < 2 || y < 2 ? new Color(0, 0.9f, 0.8f) : new Color(0.03f, 0.03f, 0.07f));
            tex.Apply(); return tex;
        }
    }
}
