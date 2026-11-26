using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ElectroLab.UI
{
    /// <summary>
    /// Pure Unity UI procedural vector graph component.
    /// Draws laboratory-grade coordinate grids, axes, simulation curves, and real-time operating point markers.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class DiodeIVGraphGraphic : MaskableGraphic
    {
        [Header("Graph Coordinate Ranges")]
        [SerializeField] private Vector2 xRange = new Vector2(0f, 0.8f);     // Min and Max V_D
        [SerializeField] private Vector2 yRange = new Vector2(0f, 15f);      // Min and Max I_D (mA or µA)

        [Header("Plot Margins (Pixels)")]
        [SerializeField] private float marginLeft = 70f;
        [SerializeField] private float marginRight = 30f;
        [SerializeField] private float marginTop = 40f;
        [SerializeField] private float marginBottom = 50f;

        [Header("Styling")]
        [SerializeField] private Color gridColor = new Color(0.04f, 0.22f, 0.35f, 0.40f);
        [SerializeField] private Color axisColor = new Color(0.0f, 0.65f, 0.85f, 0.85f);
        [SerializeField] private Color curveColor = new Color(0.0f, 0.95f, 1.0f, 1.0f);
        [SerializeField] private Color markerColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        [SerializeField] private Color crosshairColor = new Color(0.0f, 0.85f, 1.0f, 0.45f);

        [SerializeField] private float curveThickness = 3.0f;
        [SerializeField] private float axisThickness = 2.0f;
        [SerializeField] private float gridThickness = 1.0f;

        // Dynamic State
        private List<Vector2> curvePoints = new List<Vector2>();
        private Vector2 operatingPoint = Vector2.zero;
        private bool hasOperatingPoint = false;

        [Header("Associated UI Text References")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI xAxisLabel;
        [SerializeField] private TextMeshProUGUI yAxisLabel;
        [SerializeField] private TextMeshProUGUI operatingPointText;
        [SerializeField] private List<TextMeshProUGUI> xTickLabels = new List<TextMeshProUGUI>();
        [SerializeField] private List<TextMeshProUGUI> yTickLabels = new List<TextMeshProUGUI>();

        public Vector2 XRange => xRange;
        public Vector2 YRange => yRange;

        public void ConfigureGraph(
            string title,
            string xLabel,
            string yLabel,
            Vector2 newXRange,
            Vector2 newYRange,
            List<Vector2> points)
        {
            xRange = newXRange;
            yRange = newYRange;
            curvePoints = points ?? new List<Vector2>();

            if (titleText != null) titleText.text = title;
            if (xAxisLabel != null) xAxisLabel.text = xLabel;
            if (yAxisLabel != null) yAxisLabel.text = yLabel;

            UpdateTickLabels();
            SetVerticesDirty();
        }

        public void SetOperatingPoint(Vector2 op, string readoutText)
        {
            operatingPoint = op;
            hasOperatingPoint = true;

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
            if (xTickLabels != null && xTickLabels.Count > 0)
            {
                int count = xTickLabels.Count;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / (count - 1);
                    float val = Mathf.Lerp(xRange.x, xRange.y, t);
                    xTickLabels[i].text = FormatTick(val);
                }
            }

            if (yTickLabels != null && yTickLabels.Count > 0)
            {
                int count = yTickLabels.Count;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / (count - 1);
                    float val = Mathf.Lerp(yRange.x, yRange.y, t);
                    yTickLabels[i].text = FormatTick(val);
                }
            }
        }

        private string FormatTick(float val)
        {
            float abs = Mathf.Abs(val);
            if (abs < 0.0001f) return "0";
            if (abs < 0.01f) return val.ToString("F3");
            if (abs < 1.0f) return val.ToString("F2");
            if (abs < 10.0f) return val.ToString("F1");
            return val.ToString("F0");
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

            // 1. Draw Plot Frame Background Border
            DrawRectOutline(vh, plotRect, gridThickness, gridColor);

            // 2. Draw Internal Grid Lines (5 horizontal, 5 vertical)
            int divX = 5;
            for (int i = 1; i < divX; i++)
            {
                float t = (float)i / divX;
                float px = plotRect.xMin + t * plotRect.width;
                DrawLine(vh, new Vector2(px, plotRect.yMin), new Vector2(px, plotRect.yMax), gridThickness, gridColor);
            }

            int divY = 5;
            for (int i = 1; i < divY; i++)
            {
                float t = (float)i / divY;
                float py = plotRect.yMin + t * plotRect.height;
                DrawLine(vh, new Vector2(plotRect.xMin, py), new Vector2(plotRect.xMax, py), gridThickness, gridColor);
            }

            // 3. Draw Zero Axes if within visible range
            if (xRange.x <= 0f && xRange.y >= 0f)
            {
                float zeroX = DataToPixelX(0f, plotRect);
                DrawLine(vh, new Vector2(zeroX, plotRect.yMin), new Vector2(zeroX, plotRect.yMax), axisThickness, axisColor);
            }
            if (yRange.x <= 0f && yRange.y >= 0f)
            {
                float zeroY = DataToPixelY(0f, plotRect);
                DrawLine(vh, new Vector2(plotRect.xMin, zeroY), new Vector2(plotRect.xMax, zeroY), axisThickness, axisColor);
            }

            // 4. Draw Characteristic Curve Polyline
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

            // 5. Draw Operating Point Marker and Crosshairs
            if (hasOperatingPoint)
            {
                Vector2 opPixel = DataToPixel(operatingPoint, plotRect);

                // Crosshairs to zero axes or plot bounds
                float axisX = Mathf.Clamp(DataToPixelX(0f, plotRect), plotRect.xMin, plotRect.xMax);
                float axisY = Mathf.Clamp(DataToPixelY(0f, plotRect), plotRect.yMin, plotRect.yMax);

                DrawDashedLine(vh, opPixel, new Vector2(opPixel.x, axisY), 1.5f, crosshairColor, 6f, 4f);
                DrawDashedLine(vh, opPixel, new Vector2(axisX, opPixel.y), 1.5f, crosshairColor, 6f, 4f);

                // Outer halo
                DrawCircle(vh, opPixel, 8f, 16, new Color(0f, 0.95f, 1.0f, 0.4f));
                // Center disk
                DrawCircle(vh, opPixel, 4.5f, 12, markerColor);
                // Outer sharp ring
                DrawRing(vh, opPixel, 7.5f, 9f, 16, curveColor);
            }
        }

        private float DataToPixelX(float dataX, Rect plotRect)
        {
            float dx = xRange.y - xRange.x;
            if (Mathf.Abs(dx) < 1e-6f) dx = 1f;
            float t = (dataX - xRange.x) / dx;
            return plotRect.xMin + t * plotRect.width;
        }

        private float DataToPixelY(float dataY, Rect plotRect)
        {
            float dy = yRange.y - yRange.x;
            if (Mathf.Abs(dy) < 1e-6f) dy = 1f;
            float t = (dataY - yRange.x) / dy;
            return plotRect.yMin + t * plotRect.height;
        }

        private Vector2 DataToPixel(Vector2 dataPoint, Rect plotRect)
        {
            return new Vector2(DataToPixelX(dataPoint.x, plotRect), DataToPixelY(dataPoint.y, plotRect));
        }

        private void DrawLine(VertexHelper vh, Vector2 p1, Vector2 p2, float thickness, Color col)
        {
            Vector2 d = p2 - p1;
            float len = d.magnitude;
            if (len < 0.1f) return;

            Vector2 normal = new Vector2(-d.y, d.x) / len * (thickness * 0.5f);

            int startIdx = vh.currentVertCount;
            vh.AddVert(p1 - normal, col, Vector2.zero);
            vh.AddVert(p1 + normal, col, Vector2.zero);
            vh.AddVert(p2 + normal, col, Vector2.zero);
            vh.AddVert(p2 - normal, col, Vector2.zero);

            vh.AddTriangle(startIdx, startIdx + 1, startIdx + 2);
            vh.AddTriangle(startIdx + 2, startIdx + 3, startIdx);
        }

        private void DrawDashedLine(VertexHelper vh, Vector2 p1, Vector2 p2, float thickness, Color col, float dashLen, float gapLen)
        {
            Vector2 dir = p2 - p1;
            float totalLen = dir.magnitude;
            if (totalLen < 1f) return;

            Vector2 step = dir.normalized;
            float cur = 0f;
            while (cur < totalLen)
            {
                float end = Mathf.Min(cur + dashLen, totalLen);
                DrawLine(vh, p1 + step * cur, p1 + step * end, thickness, col);
                cur += dashLen + gapLen;
            }
        }

        private void DrawRectOutline(VertexHelper vh, Rect r, float thickness, Color col)
        {
            Vector2 p0 = new Vector2(r.xMin, r.yMin);
            Vector2 p1 = new Vector2(r.xMax, r.yMin);
            Vector2 p2 = new Vector2(r.xMax, r.yMax);
            Vector2 p3 = new Vector2(r.xMin, r.yMax);

            DrawLine(vh, p0, p1, thickness, col);
            DrawLine(vh, p1, p2, thickness, col);
            DrawLine(vh, p2, p3, thickness, col);
            DrawLine(vh, p3, p0, thickness, col);
        }

        private void DrawCircle(VertexHelper vh, Vector2 center, float radius, int segments, Color col)
        {
            int startIdx = vh.currentVertCount;
            vh.AddVert(center, col, Vector2.zero);

            float angleStep = (2f * Mathf.PI) / segments;
            for (int i = 0; i <= segments; i++)
            {
                float a = i * angleStep;
                Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                vh.AddVert(pos, col, Vector2.zero);
            }

            for (int i = 1; i <= segments; i++)
            {
                vh.AddTriangle(startIdx, startIdx + i, startIdx + i + 1);
            }
        }

        private void DrawRing(VertexHelper vh, Vector2 center, float innerR, float outerR, int segments, Color col)
        {
            int startIdx = vh.currentVertCount;
            float angleStep = (2f * Mathf.PI) / segments;

            for (int i = 0; i <= segments; i++)
            {
                float a = i * angleStep;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(center + dir * innerR, col, Vector2.zero);
                vh.AddVert(center + dir * outerR, col, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int c = startIdx + i * 2;
                vh.AddTriangle(c, c + 1, c + 3);
                vh.AddTriangle(c + 3, c + 2, c);
            }
        }
    }
}
