using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElectroLab.Simulation
{
    public enum DiodeOperatingMode
    {
        PNForward,
        PNReverse,
        ZenerReverse
    }

    public struct DiodeSimulationResult
    {
        public DiodeOperatingMode mode;
        public double supplyVoltage;       // 0 to 15 V
        public double diodeVoltage;        // Signed V_D (V)
        public double diodeCurrent;        // Signed I_D (A)
        public double dynamicResistance;   // Ohms (or double.PositiveInfinity)
        public bool isHighResistance;      // True if differential resistance is extremely high (> 100 MΩ)
        public double resistorVoltage;     // Voltage drop across 1 kΩ series resistor (V)
        public double currentDisplayValue; // Formatted value for display
        public string currentDisplayUnit;  // "mA" or "µA"

        public override string ToString()
        {
            string rStr;
            if (isHighResistance || double.IsInfinity(dynamicResistance) || dynamicResistance > 100e6)
                rStr = "HIGH (> 100 MΩ)";
            else if (dynamicResistance >= 1e6)
                rStr = string.Format("{0:F2} MΩ", dynamicResistance / 1e6);
            else if (dynamicResistance >= 1e3)
                rStr = string.Format("{0:F1} kΩ", dynamicResistance / 1e3);
            else
                rStr = string.Format("{0:F1} Ω", dynamicResistance);

            return string.Format("{0}: V_supply={1:F2}V, V_D={2:F3}V, I_D={3:F3}{4}, r_d={5}",
                mode, supplyVoltage, diodeVoltage, currentDisplayValue, currentDisplayUnit, rStr);
        }
    }

    /// <summary>
    /// Pure mathematical simulation model for PN junction (1N4007) and Zener diode (BZX55C5V1).
    /// Implements Shockley forward bias, reverse saturation leakage, and piecewise linear Zener breakdown.
    /// </summary>
    public static class DiodeSimulationModel
    {
        // Model Parameters (Educational 25 °C nominal values)
        public const double IS = 7e-9;           // Saturation current: 7 nA
        public const double IDEALITY_N = 1.8;    // Ideality factor n
        public const double VT = 0.02585;        // Thermal voltage V_T at 300 K (25 °C)
        public const double RS = 1000.0;         // Series protective resistor: 1 kΩ
        public const double VZ = 5.1;            // Nominal Zener breakdown voltage: 5.1 V
        public const double RZ = 5.0;            // Zener dynamic resistance above breakdown: 5 Ω

        public static readonly double VTH = IDEALITY_N * VT; // ≈ 0.04653 V

        /// <summary>
        /// Calculates the small-signal differential resistance:
        /// r_d = n*V_T / (I_S * exp(V_D / (n*V_T)))
        /// with bounded exponential evaluation to prevent overflow and underflow.
        /// </summary>
        public static double CalculateDynamicResistance(double vD)
        {
            double arg = vD / VTH;

            // In deep reverse bias (arg < -30), exp underflows and r_d is effectively infinite
            if (arg < -30.0)
            {
                return double.PositiveInfinity;
            }

            // In strong forward bias, guard against exponential overflow
            if (arg > 35.0) arg = 35.0;

            double denom = IS * Math.Exp(arg);
            if (denom <= 1e-20)
            {
                return double.PositiveInfinity;
            }

            return VTH / denom;
        }

        /// <summary>
        /// Calculates the steady-state operating point for the specified mode and supply voltage.
        /// </summary>
        public static DiodeSimulationResult Calculate(DiodeOperatingMode mode, double supplyVoltage)
        {
            // Clamp supply voltage to physical experimental range [0, 15] V
            supplyVoltage = Math.Max(0.0, Math.Min(15.0, supplyVoltage));

            var result = new DiodeSimulationResult
            {
                mode = mode,
                supplyVoltage = supplyVoltage
            };

            switch (mode)
            {
                case DiodeOperatingMode.PNForward:
                    CalculatePNForward(ref result, supplyVoltage);
                    break;

                case DiodeOperatingMode.PNReverse:
                    CalculatePNReverse(ref result, supplyVoltage);
                    break;

                case DiodeOperatingMode.ZenerReverse:
                    CalculateZenerReverse(ref result, supplyVoltage);
                    break;
            }

            return result;
        }

        /// <summary>
        /// Solves the PN forward bias operating point satisfying V_supply = V_D + I_D * R_S
        /// using the Shockley equation with a safeguarded bounded bisection-Newton solver.
        /// </summary>
        private static void CalculatePNForward(ref DiodeSimulationResult result, double vSupply)
        {
            if (vSupply <= 1e-6)
            {
                result.diodeVoltage = 0.0;
                result.diodeCurrent = 0.0;
                result.resistorVoltage = 0.0;
                // Consistent Shockley differential resistance at zero bias:
                // r_d = n*V_T / (I_S * exp(0)) = n*V_T / I_S ≈ 6.65 MΩ
                result.dynamicResistance = VTH / IS;
                result.isHighResistance = false;
                result.currentDisplayUnit = "mA";
                result.currentDisplayValue = 0.0;
                return;
            }

            // Bounded search interval: V_D is strictly between 0 and min(vSupply, 0.85V)
            double a = 0.0;
            double b = Math.Min(vSupply, 0.85);

            // Bisection pass for absolute numerical stability
            for (int i = 0; i < 30; i++)
            {
                double mid = 0.5 * (a + b);
                double arg = mid / VTH;
                if (arg > 35.0) arg = 35.0; // Overflow guard
                double iDiode = IS * (Math.Exp(arg) - 1.0);
                double f = mid + RS * iDiode - vSupply;

                if (f > 0.0) b = mid;
                else a = mid;
            }

            double vD = 0.5 * (a + b);

            // Newton-Raphson refinement for machine precision
            for (int i = 0; i < 4; i++)
            {
                double arg = vD / VTH;
                if (arg > 35.0) arg = 35.0;
                double expVal = Math.Exp(arg);
                double iDiode = IS * (expVal - 1.0);
                double f = vD + RS * iDiode - vSupply;
                double fPrime = 1.0 + (RS * IS / VTH) * expVal;
                double nextV = vD - f / fPrime;
                if (nextV >= 0.0 && nextV <= b) vD = nextV;
                else break;
            }

            // Calculate current from Ohm's law on series resistor
            double currentA = (vSupply - vD) / RS;
            if (currentA < 0.0) currentA = 0.0;

            result.diodeVoltage = vD;
            result.diodeCurrent = currentA; // Positive sign for forward current
            result.resistorVoltage = currentA * RS;

            // Small-signal dynamic resistance r_d = n*V_T / (I_S * exp(V_D / (n*V_T))) == n*V_T / (I_D + I_S)
            result.dynamicResistance = CalculateDynamicResistance(vD);
            result.isHighResistance = result.dynamicResistance > 100e6 || double.IsInfinity(result.dynamicResistance);

            result.currentDisplayUnit = "mA";
            result.currentDisplayValue = currentA * 1000.0; // Amperes to milliamperes
        }

        /// <summary>
        /// Models silicon PN diode reverse leakage with saturation current.
        /// No breakdown is simulated over the 0–15 V supply range.
        /// </summary>
        private static void CalculatePNReverse(ref DiodeSimulationResult result, double vSupply)
        {
            if (vSupply <= 1e-6)
            {
                result.diodeVoltage = 0.0;
                result.diodeCurrent = 0.0;
                result.resistorVoltage = 0.0;
                // At zero bias, r_d is n*V_T / I_S ≈ 6.65 MΩ
                result.dynamicResistance = VTH / IS;
                result.isHighResistance = false;
                result.currentDisplayUnit = "µA";
                result.currentDisplayValue = 0.0;
                return;
            }

            // Reverse current model: I_D = -I_S * (1 - exp(-V_supply / V_TH)) ≈ -I_S
            double expFactor = Math.Exp(-Math.Min(vSupply / VTH, 40.0));
            double iLeakage = IS * (1.0 - expFactor); // Positive magnitude ≈ 7 nA

            // Negative sign convention for reverse current and reverse diode voltage
            result.diodeCurrent = -iLeakage;
            result.resistorVoltage = iLeakage * RS;
            result.diodeVoltage = -(vSupply - result.resistorVoltage); // Negative sign

            // Calculate differential resistance from actual diode voltage:
            // r_d = n * V_T / (I_S * exp(V_D / (n * V_T)))
            result.dynamicResistance = CalculateDynamicResistance(result.diodeVoltage);
            result.isHighResistance = result.dynamicResistance > 100e6 || double.IsInfinity(result.dynamicResistance);

            result.currentDisplayUnit = "µA";
            result.currentDisplayValue = result.diodeCurrent * 1e6; // Amperes to microamperes (-0.007 µA)
        }

        /// <summary>
        /// Models the BZX55C5V1 Zener diode in reverse breakdown:
        /// Below V_Z (5.1 V): reverse leakage current.
        /// Above V_Z: piecewise linear breakdown with r_Z = 5 Ω and external R_S = 1000 Ω.
        /// </summary>
        private static void CalculateZenerReverse(ref DiodeSimulationResult result, double vSupply)
        {
            if (vSupply <= VZ)
            {
                // Sub-breakdown region: tiny reverse leakage
                if (vSupply <= 1e-6)
                {
                    result.diodeVoltage = 0.0;
                    result.diodeCurrent = 0.0;
                    result.resistorVoltage = 0.0;
                    result.dynamicResistance = VTH / IS;
                    result.isHighResistance = false;
                    result.currentDisplayUnit = "mA";
                    result.currentDisplayValue = 0.0;
                    return;
                }

                double expFactor = Math.Exp(-Math.Min(vSupply / VTH, 40.0));
                double iLeakage = IS * (1.0 - expFactor);

                result.diodeCurrent = -iLeakage;
                result.resistorVoltage = iLeakage * RS;
                result.diodeVoltage = -(vSupply - result.resistorVoltage);
                
                // Differential resistance from reverse leakage
                result.dynamicResistance = CalculateDynamicResistance(result.diodeVoltage);
                result.isHighResistance = result.dynamicResistance > 100e6 || double.IsInfinity(result.dynamicResistance);

                result.currentDisplayUnit = "mA";
                result.currentDisplayValue = result.diodeCurrent * 1000.0; // In mA for comparison with breakdown
            }
            else
            {
                // Zener Breakdown region (V_supply > 5.1 V)
                // Current is limited by R_S + r_Z = 1000 + 5 = 1005 Ω
                double iRev = (vSupply - VZ) / (RS + RZ); // Positive magnitude

                result.diodeCurrent = -iRev; // Negative sign convention
                result.diodeVoltage = -(VZ + iRev * RZ); // Stays pinned near -5.1 V
                result.resistorVoltage = iRev * RS;
                result.dynamicResistance = RZ; // 5.0 Ω
                result.isHighResistance = false;

                result.currentDisplayUnit = "mA";
                result.currentDisplayValue = result.diodeCurrent * 1000.0; // In mA
            }
        }

        /// <summary>
        /// Evaluates the actual model across a 0 to 15 V supply sweep to produce graph points.
        /// Returns (V_D, I_D) coordinates in appropriate units (V, mA or µA).
        /// </summary>
        public static List<Vector2> GenerateSweepCurve(DiodeOperatingMode mode, int sampleCount = 150)
        {
            var points = new List<Vector2>(sampleCount);
            double step = 15.0 / (sampleCount - 1);

            for (int i = 0; i < sampleCount; i++)
            {
                double vSupply = i * step;
                var res = Calculate(mode, vSupply);

                float x = (float)res.diodeVoltage;
                float y = (float)res.currentDisplayValue; // in mA or µA matching graph axis

                points.Add(new Vector2(x, y));
            }

            return points;
        }
    }
}
