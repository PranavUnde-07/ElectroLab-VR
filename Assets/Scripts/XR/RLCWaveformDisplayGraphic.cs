using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ElectroLab.UI
{
    /// <summary>
    /// Dual-channel laboratory oscilloscope waveform display graphic.
    /// Draws calibrated graticule grid, Channel 1 (Source Vin in Yellow),
    /// and Channel 2 (Capacitor Vc in Cyan) with accurate phase shift and amplitude scaling.
    /// Manages disconnection banners and power-off states.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RLCWaveformDisplayGraphic : MaskableGraphic
    {
        [Header("Graticule Configuration")]
        [SerializeField] private int horizontalDivisions = 8;
        [SerializeField] private int verticalDivisions = 6;
        [SerializeField] private Color graticuleColor = new Color(0.04f, 0.28f, 0.35f, 0.45f);
        [SerializeField] private Color axisColor = new Color(0.06f, 0.50f, 0.65f, 0.70f);

        [Header("Channel Colors")]
        [SerializeField] private Color ch1Color = new Color(1.0f, 0.88f, 0.15f, 1.0f); // Bright Yellow (Vin)
        [SerializeField] private Color ch2Color = new Color(0.0f, 0.90f, 1.0f, 1.0f);  // Cyan (Vc)
        [SerializeField] private float waveformThickness = 3.5f;

        [Header("Display State")]
        [SerializeField] private bool isCh1Connected = false;
        [SerializeField] private bool isCh2Connected = false;
        [SerializeField] private bool isOutputActive = false;
        [SerializeField] private float frequency = 1000f;
        [SerializeField] private float vSourcePeak = 5.0f;
        [SerializeField] private float vCapacitorPeak = 0.0f;
        [SerializeField] private float phaseAngleRad = 0.0f; // radians

        [Header("UI Text References")]
        [SerializeField] private TextMeshProUGUI textCh1Info;
        [SerializeField] private TextMeshProUGUI textCh2Info;
        [SerializeField] private TextMeshProUGUI textTimebase;
        [SerializeField] private TextMeshProUGUI textStatusBanner;

        private float ch1VoltsPerDiv = 2.0f;
        private float ch2VoltsPerDiv = 5.0f;
        private float timePerDiv = 0.0002f; // seconds/div

        public void UpdateWaveforms(
            bool ch1Connected,
            bool ch2Connected,
            bool outputOn,
            float freq,
            float sourcePeak,
            float capPeak,
            float phiRad)
        {
            isCh1Connected = ch1Connected;
            isCh2Connected = ch2Connected;
            isOutputActive = outputOn;
            frequency = Mathf.Max(10f, freq);
            vSourcePeak = sourcePeak;
            vCapacitorPeak = capPeak;
            phaseAngleRad = phiRad;

            // Auto-scale volts/div based on signal peak
            ch1VoltsPerDiv = PickVoltsPerDiv(vSourcePeak);
            ch2VoltsPerDiv = PickVoltsPerDiv(vCapacitorPeak);

            // Auto-scale timebase to display ~2-3 periods across the 8 screen divisions
            float period = 1.0f / frequency;
            timePerDiv = (period * 2.5f) / horizontalDivisions;

            UpdateReadouts();
            SetVerticesDirty();
        }

        private float PickVoltsPerDiv(float peak)
        {
            float maxDiv = 3.0f; // 3 divisions from center to top
            float needed = peak / maxDiv;
            if (needed <= 0.5f) return 0.5f;
            if (needed <= 1.0f) return 1.0f;
            if (needed <= 2.0f) return 2.0f;
            if (needed <= 5.0f) return 5.0f;
            if (needed <= 10.0f) return 10.0f;
            return 20.0f;
        }

        private void UpdateReadouts()
        {
            if (textCh1Info != null)
            {
                if (!isCh1Connected)
                    textCh1Info.text = "<color=#FF5555>CH1: VIN [DISCONNECTED]</color>";
                else if (!isOutputActive)
                    textCh1Info.text = "<color=#FFEE55>CH1: VIN | 0.0 V (OFF)</color>";
                else
                    textCh1Info.text = string.Format("<color=#FFEE55>CH1: VIN | {0:F1} Vpk [{1:F1} V/div]</color>", vSourcePeak, ch1VoltsPerDiv);
            }

            if (textCh2Info != null)
            {
                if (!isCh2Connected)
                    textCh2Info.text = "<color=#FF5555>CH2: VC [DISCONNECTED]</color>";
                else if (!isOutputActive)
                    textCh2Info.text = "<color=#00E5FF>CH2: VC | 0.0 V (OFF)</color>";
                else
                    textCh2Info.text = string.Format("<color=#00E5FF>CH2: VC | {0:F1} Vpk [{1:F1} V/div]</color>", vCapacitorPeak, ch2VoltsPerDiv);
            }

            if (textTimebase != null)
            {
                float timeMs = timePerDiv * 1000f;
                if (timeMs < 1.0f)
                    textTimebase.text = string.Format("TIME: {0:F0} µs/div", timeMs * 1000f);
                else
                    textTimebase.text = string.Format("TIME: {0:F2} ms/div", timeMs);
            }

            if (textStatusBanner != null)
            {
                if (!isOutputActive)
                    textStatusBanner.text = "<color=#FF5555>[ OUTPUT DISABLED ]</color>";
                else if (!isCh1Connected && !isCh2Connected)
                    textStatusBanner.text = "<color=#FFB300>[ PROBES DISCONNECTED ]</color>";
                else
                    textStatusBanner.text = string.Format("<color=#00FFAA>RUN | f = {0:F0} Hz</color>", frequency);
            }
        }

        public void LinkTextReferences(
            TextMeshProUGUI ch1Text,
            TextMeshProUGUI ch2Text,
            TextMeshProUGUI tbText,
            TextMeshProUGUI statusBanner)
        {
            textCh1Info = ch1Text;
            textCh2Info = ch2Text;
            textTimebase = tbText;
            textStatusBanner = statusBanner;
            UpdateReadouts();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 1f || rect.height <= 1f) return;

            // 1. Draw Outer Border
            DrawRectOutline(vh, rect, 1.5f, axisColor);

            // 2. Draw Horizontal & Vertical Grid Lines
            for (int i = 1; i < horizontalDivisions; i++)
            {
                float x = rect.xMin + (rect.width * i / horizontalDivisions);
                DrawLine(vh, new Vector2(x, rect.yMin), new Vector2(x, rect.yMax), 1.0f, graticuleColor);
            }
            for (int j = 1; j < verticalDivisions; j++)
            {
                float y = rect.yMin + (rect.height * j / verticalDivisions);
                DrawLine(vh, new Vector2(rect.xMin, y), new Vector2(rect.xMax, y), 1.0f, graticuleColor);
            }

            // 3. Draw Center Graticule Axes
            float centerY = rect.center.y;
            float centerX = rect.center.x;
            DrawLine(vh, new Vector2(rect.xMin, centerY), new Vector2(rect.xMax, centerY), 1.5f, axisColor);
            DrawLine(vh, new Vector2(centerX, rect.yMin), new Vector2(centerX, rect.yMax), 1.5f, axisColor);

            // 4. Draw Center Ticks
            int subTicks = 5;
            float divW = rect.width / horizontalDivisions;
            float divH = rect.height / verticalDivisions;
            for (int i = 0; i < horizontalDivisions * subTicks; i++)
            {
                float x = rect.xMin + i * (divW / subTicks);
                DrawLine(vh, new Vector2(x, centerY - 2f), new Vector2(x, centerY + 2f), 1f, axisColor);
            }
            for (int j = 0; j < verticalDivisions * subTicks; j++)
            {
                float y = rect.yMin + j * (divH / subTicks);
                DrawLine(vh, new Vector2(centerX - 2f, y), new Vector2(centerX + 2f, y), 1f, axisColor);
            }

            // If output is disabled, draw flat zero-volt traces if connected
            int sampleCount = 120;
            float totalTime = timePerDiv * horizontalDivisions;
            double omega = 2.0 * Math.PI * frequency;

            // 5. Draw Channel 1: Source Voltage (Yellow)
            if (isCh1Connected)
            {
                Vector2 prevPt = Vector2.zero;
                for (int i = 0; i < sampleCount; i++)
                {
                    float tNorm = i / (float)(sampleCount - 1);
                    float tSec = tNorm * totalTime;

                    double vInstant = 0.0;
                    if (isOutputActive)
                    {
                        // v_s(t) = V_pk * sin(omega*t + phi)
                        vInstant = vSourcePeak * Math.Sin(omega * tSec + phaseAngleRad);
                    }

                    float px = rect.xMin + tNorm * rect.width;
                    float py = centerY + ((float)vInstant / ch1VoltsPerDiv) * divH;
                    py = Mathf.Clamp(py, rect.yMin, rect.yMax);

                    Vector2 curPt = new Vector2(px, py);
                    if (i > 0)
                    {
                        DrawLine(vh, prevPt, curPt, waveformThickness, ch1Color);
                    }
                    prevPt = curPt;
                }
            }

            // 6. Draw Channel 2: Capacitor Voltage (Cyan)
            if (isCh2Connected)
            {
                Vector2 prevPt = Vector2.zero;
                for (int i = 0; i < sampleCount; i++)
                {
                    float tNorm = i / (float)(sampleCount - 1);
                    float tSec = tNorm * totalTime;

                    double vInstant = 0.0;
                    if (isOutputActive)
                    {
                        // v_c(t) lags current by 90 deg: sin(omega*t - pi/2) = -cos(omega*t)
                        vInstant = vCapacitorPeak * Math.Sin(omega * tSec - (Math.PI * 0.5));
                    }

                    float px = rect.xMin + tNorm * rect.width;
                    float py = centerY + ((float)vInstant / ch2VoltsPerDiv) * divH;
                    py = Mathf.Clamp(py, rect.yMin, rect.yMax);

                    Vector2 curPt = new Vector2(px, py);
                    if (i > 0)
                    {
                        DrawLine(vh, prevPt, curPt, waveformThickness, ch2Color);
                    }
                    prevPt = curPt;
                }
            }
        }

        private void DrawLine(VertexHelper vh, Vector2 p1, Vector2 p2, float thickness, Color col)
        {
            Vector2 dir = (p2 - p1).normalized;
            Vector2 normal = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);

            int baseIdx = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = col;

            v.position = p1 - normal; vh.AddVert(v);
            v.position = p1 + normal; vh.AddVert(v);
            v.position = p2 + normal; vh.AddVert(v);
            v.position = p2 - normal; vh.AddVert(v);

            vh.AddTriangle(baseIdx + 0, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx + 2, baseIdx + 3, baseIdx + 0);
        }

        private void DrawRectOutline(VertexHelper vh, Rect r, float thickness, Color col)
        {
            Vector2 bl = new Vector2(r.xMin, r.yMin);
            Vector2 tl = new Vector2(r.xMin, r.yMax);
            Vector2 tr = new Vector2(r.xMax, r.yMax);
            Vector2 br = new Vector2(r.xMax, r.yMin);

            DrawLine(vh, bl, tl, thickness, col);
            DrawLine(vh, tl, tr, thickness, col);
            DrawLine(vh, tr, br, thickness, col);
            DrawLine(vh, br, bl, thickness, col);
        }
    }
}
