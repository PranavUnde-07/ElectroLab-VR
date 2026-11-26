using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ElectroLab.UI
{
    /// <summary>
    /// Procedural vector frequency response graph for the R-L-C Series Circuit.
    /// Plots RMS Current (mA) against a Logarithmic Frequency axis (100 Hz to 10 kHz).
    /// Features logarithmic grid lines, resonance frequency highlight, and real-time operating point marker.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RLCFrequencyResponseGraphic : MaskableGraphic
    {
        [Header("Frequency & Current Range")]
        [SerializeField] private float minFrequency = 100.0f;
        [SerializeField] private float maxFrequency = 10000.0f;
        [SerializeField] private float maxCurrent = 40.0f; // mA

        [Header("Plot Margins (Pixels)")]
        [SerializeField] private float marginLeft = 70f;
        [SerializeField] private float marginRight = 35f;
        [SerializeField] private float marginTop = 45f;
        [SerializeField] private float marginBottom = 50f;

        [Header("Styling")]
        [SerializeField] private Color gridColor = new Color(0.04f, 0.22f, 0.35f, 0.40f);
        [SerializeField] private Color axisColor = new Color(0.0f, 0.65f, 0.85f, 0.85f);
        [SerializeField] private Color curveColor = new Color(0.0f, 0.95f, 1.0f, 1.0f);
        [SerializeField] private Color resonanceMarkerColor = new Color(1.0f, 0.35f, 0.95f, 0.85f);
        [SerializeField] private Color operatingPointColor = new Color(1.0f, 0.92f, 0.15f, 1.0f);
        [SerializeField] private Color crosshairColor = new Color(1.0f, 0.92f, 0.15f, 0.45f);

        [SerializeField] private float curveThickness = 3.0f;
        [SerializeField] private float axisThickness = 2.0f;
        [SerializeField] private float gridThickness = 1.0f;

        // Dynamic State
        private List<Vector2> curvePoints = new List<Vector2>();
        private float resonantFreq = 3062.9f;
        private Vector2 operatingPoint = Vector2.zero;
        private bool hasOperatingPoint = false;

        [Header("Associated UI Text References")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI xAxisLabel;
        [SerializeField] private TextMeshProUGUI yAxisLabel;
        [SerializeField] private TextMeshProUGUI operatingPointText;
        [SerializeField] private List<TextMeshProUGUI> xTickLabels = new List<TextMeshProUGUI>();
        [SerializeField] private List<TextMeshProUGUI> yTickLabels = new List<TextMeshProUGUI>();

        public void ConfigureCurve(List<Vector2> points, float f0, float peakCurrent)
        {
            curvePoints = points ?? new List<Vector2>();
            resonantFreq = f0;
            maxCurrent = Mathf.Max(35.0f, peakCurrent * 1.15f);

            UpdateTickLabels();
            SetVerticesDirty();
        }

        public void SetOperatingPoint(float frequency, float currentMilliAmps, bool isActive, string readoutText)
        {
            hasOperatingPoint = isActive;
            operatingPoint = new Vector2(frequency, currentMilliAmps);

            if (operatingPointText != null && !string.IsNullOrEmpty(readoutText))
            {
                operatingPointText.text = readoutText;
            }

            SetVerticesDirty();
        }

        public void LinkTextReferences(
            TextMeshProUGUI title,
            TextMeshProUGUI xLabel,
            TextMeshProUGUI yLabel,
            TextMeshProUGUI opText,
            List<TextMeshProUGUI> xTicks,
            List<TextMeshProUGUI> yTicks)
        {
            titleText = title;
            xAxisLabel = xLabel;
            yAxisLabel = yLabel;
            operatingPointText = opText;
            xTickLabels = xTicks ?? new List<TextMeshProUGUI>();
            yTickLabels = yTicks ?? new List<TextMeshProUGUI>();
            UpdateTickLabels();
        }

        private void UpdateTickLabels()
        {
            // Log frequency ticks: 100, 200, 500, 1000, 2000, 3063 (f0), 5000, 10000
            if (xTickLabels != null && xTickLabels.Count >= 5)
            {
                float[] stdTicks = { 100f, 300f, 1000f, 3063f, 10000f };
                for (int i = 0; i < Mathf.Min(xTickLabels.Count, stdTicks.Length); i++)
                {
                    if (stdTicks[i] >= 1000f)
                        xTickLabels[i].text = (stdTicks[i] / 1000f).ToString("F1") + "k";
                    else
                        xTickLabels[i].text = stdTicks[i].ToString("F0");
                }
            }

            if (yTickLabels != null && yTickLabels.Count > 0)
            {
                int count = yTickLabels.Count;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / (count - 1);
                    float val = Mathf.Lerp(0f, maxCurrent, t);
                    yTickLabels[i].text = val.ToString("F0");
                }
            }
        }

        private float FreqToNormX(float f)
        {
            float logMin = Mathf.Log10(Mathf.Max(1.0f, minFrequency));
            float logMax = Mathf.Log10(Mathf.Max(minFrequency * 1.1f, maxFrequency));
            float logF = Mathf.Log10(Mathf.Clamp(f, minFrequency, maxFrequency));
            return Mathf.Clamp01((logF - logMin) / (logMax - logMin));
        }

        private Vector2 DataToPixel(Vector2 dataPt, Rect plotRect)
        {
            float normX = FreqToNormX(dataPt.x);
            float normY = Mathf.Clamp01(dataPt.y / maxCurrent);

            return new Vector2(
                plotRect.xMin + normX * plotRect.width,
                plotRect.yMin + normY * plotRect.height
            );
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect rect = GetPixelAdjustedRect();
            Rect plotRect = new Rect(
                rect.xMin + marginLeft,
                rect.yMin + marginBottom,
                rect.width - (marginLeft + marginRight),
                rect.height - (marginTop + marginBottom)
            );

            if (plotRect.width <= 1f || plotRect.height <= 1f) return;

            // 1. Draw Border
            DrawRectOutline(vh, plotRect, gridThickness, gridColor);

            // 2. Draw Logarithmic Frequency Grid Lines (100, 200, 500, 1k, 2k, 5k, 10k)
            float[] logGridFrequencies = { 200f, 500f, 1000f, 2000f, 5000f };
            foreach (float gf in logGridFrequencies)
            {
                float px = plotRect.xMin + FreqToNormX(gf) * plotRect.width;
                DrawLine(vh, new Vector2(px, plotRect.yMin), new Vector2(px, plotRect.yMax), gridThickness, gridColor);
            }

            // 3. Draw Linear Current Grid Lines (4 horizontal divisions)
            int divY = 4;
            for (int i = 1; i < divY; i++)
            {
                float t = (float)i / divY;
                float py = plotRect.yMin + t * plotRect.height;
                DrawLine(vh, new Vector2(plotRect.xMin, py), new Vector2(plotRect.xMax, py), gridThickness, gridColor);
            }

            // 4. Draw Resonant Frequency Vertical Guideline (f0)
            if (resonantFreq >= minFrequency && resonantFreq <= maxFrequency)
            {
                float f0X = plotRect.xMin + FreqToNormX(resonantFreq) * plotRect.width;
                DrawLine(vh, new Vector2(f0X, plotRect.yMin), new Vector2(f0X, plotRect.yMax), 1.5f, resonanceMarkerColor);
            }

            // 5. Draw Axes
            DrawLine(vh, new Vector2(plotRect.xMin, plotRect.yMin), new Vector2(plotRect.xMax, plotRect.yMin), axisThickness, axisColor);
            DrawLine(vh, new Vector2(plotRect.xMin, plotRect.yMin), new Vector2(plotRect.xMin, plotRect.yMax), axisThickness, axisColor);

            // 6. Draw Resonance Curve Polyline
            if (curvePoints != null && curvePoints.Count > 1)
            {
                Vector2 prevPixel = DataToPixel(curvePoints[0], plotRect);
                for (int i = 1; i < curvePoints.Count; i++)
                {
                    Vector2 curPixel = DataToPixel(curvePoints[i], plotRect);
                    DrawLine(vh, prevPixel, curPixel, curveThickness, curveColor);
                    prevPixel = curPixel;
                }
            }

            // 7. Draw Active Operating Point Marker and Crosshairs
            if (hasOperatingPoint && operatingPoint.x >= minFrequency && operatingPoint.x <= maxFrequency)
            {
                Vector2 opPixel = DataToPixel(operatingPoint, plotRect);

                // Crosshairs
                DrawLine(vh, new Vector2(opPixel.x, plotRect.yMin), new Vector2(opPixel.x, plotRect.yMax), 1.0f, crosshairColor);
                DrawLine(vh, new Vector2(plotRect.xMin, opPixel.y), new Vector2(plotRect.xMax, opPixel.y), 1.0f, crosshairColor);

                // Circular marker dot
                DrawCircle(vh, opPixel, 5.0f, operatingPointColor);
                DrawCircleOutline(vh, opPixel, 7.5f, 1.5f, Color.white);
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

        private void DrawCircle(VertexHelper vh, Vector2 center, float radius, Color col)
        {
            int segments = 12;
            int centerIdx = vh.currentVertCount;

            UIVertex cv = UIVertex.simpleVert;
            cv.color = col;
            cv.position = center;
            vh.AddVert(cv);

            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (Mathf.PI * 2f) / segments;
                UIVertex v = UIVertex.simpleVert;
                v.color = col;
                v.position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vh.AddVert(v);

                if (i > 0)
                {
                    vh.AddTriangle(centerIdx, centerIdx + i, centerIdx + i + 1);
                }
            }
        }

        private void DrawCircleOutline(VertexHelper vh, Vector2 center, float radius, float thickness, Color col)
        {
            int segments = 14;
            float prevAngle = 0f;
            Vector2 prevPt = center + new Vector2(Mathf.Cos(prevAngle), Mathf.Sin(prevAngle)) * radius;

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (Mathf.PI * 2f) / segments;
                Vector2 pt = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                DrawLine(vh, prevPt, pt, thickness, col);
                prevPt = pt;
            }
        }
    }
}
