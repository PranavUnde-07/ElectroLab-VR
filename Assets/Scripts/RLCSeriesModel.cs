using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElectroLab.Simulation
{
    [System.Serializable]
    public struct RLCResult
    {
        public double frequency;         // Hz
        public double sourcePeakVoltage;  // V peak
        public double sourceRmsVoltage;   // V rms
        public double angularFrequency;   // rad/s (omega)
        public double inductiveReactance; // Ohms (XL)
        public double capacitiveReactance;// Ohms (XC)
        public double impedance;         // Ohms (Z)
        public double rmsCurrent;        // A (I_rms)
        public double currentMilliAmps;  // mA
        public double phaseAngleRad;     // radians (phi)
        public double phaseAngleDeg;     // degrees
        public double capacitorRmsVoltage;// V (Vc_rms)
        public double inductorRmsVoltage; // V (Vl_rms)
        public double resistorRmsVoltage; // V (Vr_rms)
        public double resonantFrequency; // Hz (f0)
        public double qualityFactor;     // Q
        public bool isResonant;          // within 1 Hz of resonance
    }

    /// <summary>
    /// Pure mathematical simulation model for an R-L-C Series AC Circuit.
    /// Evaluates reactive impedance, RMS current, phase angle, and individual component voltages.
    /// Provides theoretical frequency sweeps and instantaneous time-domain waveform sampling.
    /// </summary>
    public static class RLCSeriesModel
    {
        // Physical component values identified on the laboratory workstation
        public const double DefaultResistance = 100.0;    // 100 Ohms
        public const double DefaultInductance = 0.027;    // 27 mH = 0.027 H
        public const double DefaultCapacitance = 1.0e-7;  // 0.1 uF = 100 nF = 1e-7 F

        public const double MinFrequency = 100.0;
        public const double MaxFrequency = 10000.0;
        public const double MinPeakVoltage = 0.0;
        public const double MaxPeakVoltage = 10.0;

        /// <summary>
        /// Calculates the theoretical resonant frequency f0 = 1 / (2 * pi * sqrt(L * C)).
        /// </summary>
        public static double CalculateResonantFrequency(double inductance = DefaultInductance, double capacitance = DefaultCapacitance)
        {
            if (inductance <= 0.0 || capacitance <= 0.0) return 0.0;
            return 1.0 / (2.0 * Math.PI * Math.Sqrt(inductance * capacitance));
        }

        /// <summary>
        /// Calculates the ideal series circuit quality factor Q = (1 / R) * sqrt(L / C).
        /// </summary>
        public static double CalculateQualityFactor(double resistance = DefaultResistance, double inductance = DefaultInductance, double capacitance = DefaultCapacitance)
        {
            if (resistance <= 0.0 || inductance <= 0.0 || capacitance <= 0.0) return 0.0;
            return (1.0 / resistance) * Math.Sqrt(inductance / capacitance);
        }

        /// <summary>
        /// Evaluates all AC circuit parameters for a given frequency and peak source voltage.
        /// </summary>
        public static RLCResult Calculate(
            double frequency,
            double peakVoltage,
            double resistance = DefaultResistance,
            double inductance = DefaultInductance,
            double capacitance = DefaultCapacitance)
        {
            RLCResult res = new RLCResult();

            // Safe clamping and validation
            frequency = Math.Max(1.0, frequency);
            peakVoltage = Math.Max(0.0, peakVoltage);
            resistance = Math.Max(0.001, resistance);
            inductance = Math.Max(1.0e-9, inductance);
            capacitance = Math.Max(1.0e-12, capacitance);

            res.frequency = frequency;
            res.sourcePeakVoltage = peakVoltage;
            res.sourceRmsVoltage = peakVoltage / Math.Sqrt(2.0);

            double omega = 2.0 * Math.PI * frequency;
            res.angularFrequency = omega;

            double xl = omega * inductance;
            double xc = 1.0 / (omega * capacitance);
            res.inductiveReactance = xl;
            res.capacitiveReactance = xc;

            double reactDiff = xl - xc;
            double z = Math.Sqrt((resistance * resistance) + (reactDiff * reactDiff));
            res.impedance = Math.Max(resistance, z);

            double iRms = (res.impedance > 0.0) ? (res.sourceRmsVoltage / res.impedance) : 0.0;
            res.rmsCurrent = iRms;
            res.currentMilliAmps = iRms * 1000.0;

            res.phaseAngleRad = Math.Atan2(reactDiff, resistance);
            res.phaseAngleDeg = res.phaseAngleRad * (180.0 / Math.PI);

            res.capacitorRmsVoltage = iRms * xc;
            res.inductorRmsVoltage = iRms * xl;
            res.resistorRmsVoltage = iRms * resistance;

            res.resonantFrequency = CalculateResonantFrequency(inductance, capacitance);
            res.qualityFactor = CalculateQualityFactor(resistance, inductance, capacitance);
            res.isResonant = Math.Abs(frequency - res.resonantFrequency) < 1.0;

            return res;
        }

        /// <summary>
        /// Generates a logarithmic frequency response curve (Current in mA vs Frequency in Hz).
        /// Returns Vector2 points where x = frequency (Hz) and y = I_rms (mA).
        /// </summary>
        public static List<Vector2> GenerateFrequencyResponseCurve(
            double peakVoltage,
            int sampleCount = 350,
            double minFreq = MinFrequency,
            double maxFreq = MaxFrequency,
            double resistance = DefaultResistance,
            double inductance = DefaultInductance,
            double capacitance = DefaultCapacitance)
        {
            var list = new List<Vector2>(sampleCount);
            if (sampleCount < 10) sampleCount = 10;

            double logMin = Math.Log10(Math.Max(1.0, minFreq));
            double logMax = Math.Log10(Math.Max(minFreq * 1.1, maxFreq));
            double f0 = CalculateResonantFrequency(inductance, capacitance);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = i / (double)(sampleCount - 1);
                double logF = logMin + t * (logMax - logMin);
                double f = Math.Pow(10.0, logF);

                var r = Calculate(f, peakVoltage, resistance, inductance, capacitance);
                list.Add(new Vector2((float)f, (float)r.currentMilliAmps));
            }

            // Ensure exact resonance peak point is included in curve
            if (f0 >= minFreq && f0 <= maxFreq)
            {
                var r0 = Calculate(f0, peakVoltage, resistance, inductance, capacitance);
                Vector2 peakPt = new Vector2((float)f0, (float)r0.currentMilliAmps);
                
                int insertIdx = list.FindIndex(p => p.x > f0);
                if (insertIdx >= 0)
                    list.Insert(insertIdx, peakPt);
                else
                    list.Add(peakPt);
            }

            return list;
        }

        /// <summary>
        /// Evaluates instantaneous voltages at normalized time t (seconds).
        /// Returns (v_source, v_capacitor) in instantaneous Volts.
        /// Current is used as the zero-phase reference:
        ///   i(t)   = sqrt(2)*I_rms * sin(omega*t)
        ///   v_s(t) = sqrt(2)*Vs_rms * sin(omega*t + phi)
        ///   v_c(t) = sqrt(2)*Vc_rms * sin(omega*t - pi/2)
        /// </summary>
        public static void SampleWaveforms(
            RLCResult result,
            double t,
            out double vSource,
            out double vCapacitor)
        {
            double omega = result.angularFrequency;
            double phi = result.phaseAngleRad;

            double vSourcePeak = result.sourcePeakVoltage;
            double vCapacitorPeak = result.capacitorRmsVoltage * Math.Sqrt(2.0);

            vSource = vSourcePeak * Math.Sin(omega * t + phi);
            vCapacitor = vCapacitorPeak * Math.Sin(omega * t - (Math.PI * 0.5));
        }
    }
}
