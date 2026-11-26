// Fsh UI - dark + neon panel floating in front of you. Built entirely in code (no prefabs needed).
// Controls (either controller):  Stick up/down = pick row   Stick left/right = change value
//                                A = press button row       B = next tab    X = save as custom preset
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Fsh
{
    public class FshUI : MonoBehaviour
    {
        static readonly Color Bg = new Color(0.04f, 0.04f, 0.08f, 0.94f);
        static readonly Color Neon = new Color(0.0f, 1f, 0.85f);
        static readonly Color Neon2 = new Color(1f, 0.1f, 0.85f);
        static readonly Color Dim = new Color(0.55f, 0.6f, 0.7f);

        class Row { public string label; public Func<string> value; public Action<int> change; public Action press; }

        Transform _head; FshCam _cam; Font _font;
        RectTransform _list; Text _title, _status, _tabs;
        readonly List<Row> _rows = new List<Row>();
        readonly List<Text> _rowTexts = new List<Text>();
        int _tab, _sel; float _repeat;
        string _pendingStatus;
        static readonly string[] TabNames = { "CAMERA", "RENDER", "PRESETS", "CREDITS" };

        public void Init(Transform head, FshCam cam)
        {
            _head = head; _cam = cam;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildTab();
            Recenter();
        }

        // ---------------- layout ----------------
        void BuildCanvas()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(1400, 760);
            rt.localScale = Vector3.one * 0.001f;

            Panel(rt, Vector2.zero, rt.sizeDelta, Bg);
            Panel(rt, new Vector2(0, 375), new Vector2(1400, 6), Neon);   // top glow line
            Panel(rt, new Vector2(0, -375), new Vector2(1400, 6), Neon2); // bottom glow line

            _title = Label(rt, "FSH", 64, new Vector2(-560, 320), new Vector2(260, 80), Neon, FontStyle.Bold);
            _tabs = Label(rt, "", 30, new Vector2(-120, 320), new Vector2(620, 60), Dim);
            Label(rt, "Quest 3 tuner", 24, new Vector2(-560, 272), new Vector2(260, 40), Neon2);
            Label(rt, "by Roseisonvr", 22, new Vector2(560, 320), new Vector2(240, 40), Neon2).alignment = TextAnchor.MiddleRight;

            var listGo = new GameObject("List", typeof(RectTransform));
            _list = listGo.GetComponent<RectTransform>();
            _list.SetParent(rt, false);
            _list.anchoredPosition = new Vector2(-300, -20);
            _list.sizeDelta = new Vector2(760, 540);

            // camera preview on the right
            Panel(rt, new Vector2(370, 40), new Vector2(604, 344), Neon);
            var raw = new GameObject("Preview", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            raw.rectTransform.SetParent(rt, false);
            raw.rectTransform.anchoredPosition = new Vector2(370, 40);
            raw.rectTransform.sizeDelta = new Vector2(596, 336);
            raw.texture = _cam.output;
            Label(rt, "LIVE FSH CAM", 24, new Vector2(370, 240), new Vector2(600, 36), Neon);

            _status = Label(rt, "Ready.", 26, new Vector2(370, -230), new Vector2(600, 160), Dim);
            Label(rt, "Stick: move/change   A: press   B: tab   X: save preset   Grip+Stick click: recenter",
                  20, new Vector2(0, -340), new Vector2(1360, 34), Dim);
        }

        void BuildTab()
        {
            _rows.Clear(); _sel = 0;
            var p = FshSettings.Current;
            switch (_tab)
            {
                case 0:
                    Add("Mode", () => Nice(p.camMode.ToString()), d => p.camMode = (CamMode)(((int)p.camMode + d + 4) % 4));
                    Add("FOV", () => $"{p.camFov:0}°", d => p.camFov = Mathf.Clamp(p.camFov + d * 5, 40, 130));
                    Add("Smoothness", () => Bar(p.smoothness / 0.98f), d => p.smoothness = Mathf.Clamp(p.smoothness + d * 0.05f, 0, 0.98f));
                    Add("> Place tripod here", null, null, () => { _cam.PlaceTripod(); Status("Tripod placed in front of you."); });
                    break;
                case 1:
                    Add("Resolution", () => $"{p.resScale:0.00}x  ({Mathf.RoundToInt(FshSettings.BaseW * p.resScale)}x{Mathf.RoundToInt(FshSettings.BaseH * p.resScale)})",
                        d => p.resScale = Mathf.Clamp((float)Math.Round(p.resScale + d * 0.05f, 2), 0.6f, 1.6f));
                    Add("Refresh rate", () => $"{p.refreshRate} Hz", d => {
                        int i = Array.IndexOf(FshSettings.RefreshRates, p.refreshRate);
                        p.refreshRate = FshSettings.RefreshRates[Mathf.Clamp(i + d, 0, FshSettings.RefreshRates.Length - 1)]; });
                    Add("Foveation", () => p.foveation == 0 ? "Off" : $"Level {p.foveation}", d => p.foveation = Mathf.Clamp(p.foveation + d, 0, 4));
                    Add("Dynamic foveation", () => p.dynamicFoveation ? "ON" : "OFF", d => p.dynamicFoveation = !p.dynamicFoveation);
                    Add("Sharpening (Fsh only)", () => p.sharpen ? "ON" : "OFF", d => { p.sharpen = !p.sharpen; FshBootstrap.ApplyLocal(); });
                    Add("CPU level", () => Bar(p.cpuLevel / 5f) + $" {p.cpuLevel}", d => p.cpuLevel = Mathf.Clamp(p.cpuLevel + d, 0, 5));
                    Add("GPU level", () => Bar(p.gpuLevel / 5f) + $" {p.gpuLevel}", d => p.gpuLevel = Mathf.Clamp(p.gpuLevel + d, 0, 5));
                    Add("> APPLY TO HEADSET", null, null, ApplyAsync);
                    Add("> Reset to Meta defaults", null, null, () => RunAsync(FshSettings.ResetHeadset));
                    break;
                case 2:
                    foreach (var b in FshSettings.BuiltIn) { var bp = b; Add("> " + bp.name, () => "built-in", null, () => Use(bp)); }
                    foreach (var c in FshSettings.Custom) { var cp = c; Add("> " + cp.name, () => "custom", null, () => Use(cp)); }
                    Add("+ Save current as preset", null, null, () => { FshSettings.SaveAsCustom(); BuildTab(); Status("Saved."); });
                    break;
                case 3:
                    Add("Fsh", () => "v1.0", null);
                    Add("Made by", () => "Roseisonvr", null);
                    Add("Free forever", () => "no premium", null);
                    break;
            }
            RedrawRows();
        }

        void Add(string label, Func<string> value, Action<int> change, Action press = null) =>
            _rows.Add(new Row { label = label, value = value, change = change, press = press });

        void Use(FshProfile src)
        {
            FshSettings.Current = src.Clone(); FshSettings.Save(); FshBootstrap.ApplyLocal();
            Status($"Loaded '{src.name}'. Go to RENDER > Apply to push it to the headset.");
        }

        void RedrawRows()
        {
            foreach (var t in _rowTexts) Destroy(t.gameObject);
            _rowTexts.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                var t = Label(_list, "", 32, new Vector2(0, 240 - i * 56), new Vector2(760, 52), Color.white);
                t.alignment = TextAnchor.MiddleLeft;
                _rowTexts.Add(t);
            }
            string tabs = "";
            for (int i = 0; i < TabNames.Length; i++) tabs += i == _tab ? $"<color=#00FFD9>[ {TabNames[i]} ]</color>   " : TabNames[i] + "   ";
            _tabs.text = tabs;
        }

        // ---------------- input ----------------
        void Update()
        {
            if (_pendingStatus != null) { Status(_pendingStatus); _pendingStatus = null; }

            Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick) + OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick);
            _repeat -= Time.deltaTime;
            if (stick.magnitude < 0.5f) _repeat = 0;
            else if (_repeat <= 0)
            {
                _repeat = 0.22f;
                if (Mathf.Abs(stick.y) > Mathf.Abs(stick.x)) _sel = (_sel + (stick.y > 0 ? -1 : 1) + _rows.Count) % _rows.Count;
                else { _rows[_sel].change?.Invoke(stick.x > 0 ? 1 : -1); FshSettings.Save(); }
            }

            if (OVRInput.GetDown(OVRInput.Button.One)) _rows[_sel].press?.Invoke();
            if (OVRInput.GetDown(OVRInput.Button.Two)) { _tab = (_tab + 1) % TabNames.Length; BuildTab(); }
            if (OVRInput.GetDown(OVRInput.Button.Three)) { FshSettings.SaveAsCustom(); Status("Saved as custom preset."); if (_tab == 2) BuildTab(); }
            if (OVRInput.Get(OVRInput.Button.PrimaryHandTrigger) && OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick)) Recenter();

            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i]; bool on = i == _sel;
                string v = r.value != null ? r.value() : "";
                string arrows = r.change != null && on ? $"<color=#FF1AD9>◄</color> {v} <color=#FF1AD9>►</color>" : v;
                _rowTexts[i].text = (on ? "<color=#00FFD9>▌ " : "<color=#8C99B3>  ") + r.label + "</color>" +
                                    (v.Length > 0 ? "   <color=#FFFFFF>" + arrows + "</color>" : "");
            }
        }

        void ApplyAsync() => RunAsync(() => FshSettings.ApplyToHeadset(FshSettings.Current));

        void RunAsync(Func<string> job)
        {
            Status("Talking to headset... (accept the debugging popup if it appears)");
            Task.Run(() => { try { _pendingStatus = job(); } catch (Exception e) { _pendingStatus = "Error: " + e.Message; } });
        }

        void Recenter()
        {
            var fwd = Vector3.ProjectOnPlane(_head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            transform.position = _head.position + fwd * 1.3f;
            transform.rotation = Quaternion.LookRotation(fwd);
        }

        void Status(string s) => _status.text = s;

        // ---------------- helpers ----------------
        static string Nice(string s) => System.Text.RegularExpressions.Regex.Replace(s, "(\\B[A-Z])", " $1");
        static string Bar(float v) { int n = Mathf.RoundToInt(Mathf.Clamp01(v) * 10); return new string('█', n) + new string('░', 10 - n); }

        Image Panel(RectTransform parent, Vector2 pos, Vector2 size, Color c)
        {
            var img = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.rectTransform.anchoredPosition = pos; img.rectTransform.sizeDelta = size; img.color = c;
            return img;
        }

        Text Label(RectTransform parent, string s, int size, Vector2 pos, Vector2 box, Color c, FontStyle style = FontStyle.Normal)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.rectTransform.SetParent(parent, false);
            t.rectTransform.anchoredPosition = pos; t.rectTransform.sizeDelta = box;
            t.font = _font; t.fontSize = size; t.color = c; t.fontStyle = style; t.text = s;
            t.supportRichText = true; t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
