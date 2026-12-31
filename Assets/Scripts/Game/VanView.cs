using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// Sitting at the van's screens. The real monitor is too small to read from a sofa, so pressing A at it
    /// fills the TV: the camera feed large, the crew's nerves, the activity trace and what the sensors heard.
    /// </summary>
    public partial class VanStation
    {
        bool open, closing; int openFrame; RenderTexture bigTex;
        readonly List<string> log = new List<string>(); readonly List<float> logAt = new List<float>();
        /// <summary>The big view is up, so the walking HUD should get out of the way.</summary>
        public static bool Viewing => current && current.open;

        void Sit()
        {
            if (open || Player.I == null) return; open = true; closing = false; openFrame = Time.frameCount; feedT = 0; boardT = 0; Player.I.Locked = true;
            if (!bigTex) bigTex = new RenderTexture(960, 540, 24); Art.Play("switch", Player.I.Head, .4f, 4, 1.5f);
        }
        // You are let go a frame late, so the button that closed the screen doesn't also make you crouch.
        void Stand() { if (!open) return; open = false; closing = true; feedT = 0; if (feedCam) feedCam.targetTexture = feedTex; if (bigTex) bigTex.Release(); }
        void ViewInput()
        {
            if (closing) { closing = false; if (Player.I) Player.I.Locked = false; }
            if (!open) return;
            var me = m.Me;
            if (me == null || !me.Alive || m.Over || App.I.Busy) { Stand(); return; }
            if (Time.frameCount == openFrame) return;
            if (Pad.Back || Pad.Interact) { Stand(); return; }
            int turn = Pad.Next || Pad.Right ? 1 : Pad.Torch || Pad.Left ? -1 : 0, n = Cams().Count;
            if (turn != 0 && n > 1) { feed = ((feed + turn) % n + n) % n; feedT = 0; boardT = 0; Art.Play("switch", Player.I.Head, .4f, 4, 1.5f); }
        }
        void Log(string what)
        {
            if (log.Count > 0 && log[0] == what && m.Clock - logAt[0] < 4) { logAt[0] = m.Clock; return; }
            log.Insert(0, what); logAt.Insert(0, m.Clock); if (log.Count > 6) { log.RemoveAt(6); logAt.RemoveAt(6); }
        }
        void DrawView()
        {
            var back = new Color(.015f, .025f, .02f, .97f); var green = new Color(.62f, 1, .68f);
            Ui.Box(-400, -200, 2720, 1480, back);
            var cams = Cams(); bool jammed = m.Hunting;
            Ui.Box(76, 96, 1148, 658, new Color(0, 0, 0, 1));
            if (cams.Count > 0 && !jammed && bigTex) GUI.DrawTexture(new Rect(90, 110, 1120, 630), bigTex, ScaleMode.StretchToFill, false);
            else Ui.Text(jammed ? "NO SIGNAL" : "NO CAMERAS OUT", 90, 425, 1120, 60, green, null, TextAnchor.MiddleCenter);
            Ui.Text(screenText.text.Trim(), 90, 60, 1120, 34, green);
            Ui.Text(boardText.text, 1270, 96, 580, 30, green);
            // The activity trace, and what tripped lately.
            Ui.Box(90, 778, 1120, 2, green);
            for (int i = 0; i < ActivityMeter.Samples; i++)
            {
                float v = i == ActivityMeter.Samples - 1 ? Mathf.Max(meter.History[i], meter.Level) : meter.History[i]; float h = 4 + v * 14; float step = 1120f / ActivityMeter.Samples;
                Ui.Box(90 + i * step, 932 - h, step - 4, h, v >= 7 ? Ui.Red : green);
            }
            for (int i = 0; i < log.Count; i++) Ui.Text(log[i] + "  " + Mathf.RoundToInt(m.Clock - logAt[i]) + "s ago", 1270, 700 + i * 40, 580, 28, i == 0 ? Ui.Bone : Ui.Dim);
            float x = 90; Back("B", "Get up", ref x); if (cams.Count > 1) { Back("LB", "Last camera", ref x); Back("RB", "Next camera", ref x); }
        }
        static void Back(string key, string what, ref float x) { x += Ui.Glyph(key, x, 990) + 12; Ui.Text(what, x, 991, 320, 28, Ui.Dim, null, TextAnchor.MiddleLeft); x += Ui.Width(what, 28) + 44; }
    }
}
