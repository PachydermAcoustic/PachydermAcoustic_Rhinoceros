//'Pachyderm-Acoustic: Geometrical Acoustics for Rhinoceros (GPL)   
//' 
//'This file is part of Pachyderm-Acoustic. 
//' 
//'Copyright (c) 2008-2026, Open Research in Acoustical Science and Education, Inc. - a 501(c)3 nonprofit 
//'Pachyderm-Acoustic is free software; you can redistribute it and/or modify 
//'it under the terms of the GNU General Public License as published 
//'by the Free Software Foundation; either version 3 of the License, or 
//'(at your option) any later version. 
//'Pachyderm-Acoustic is distributed in the hope that it will be useful, 
//'but WITHOUT ANY WARRANTY; without even the implied warranty of 
//'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the 
//'GNU General Public License for more details. 
//' 
//'You should have received a copy of the GNU General Public 
//'License along with Pachyderm-Acoustic; if not, write to the Free Software 
//'Foundation, Inc., 675 Mass Ave, Cambridge, MA 02139, USA. 
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Rhino;
using Rhino.Commands;
using Rhino.Geometry;
using Rhino.Input;
using Rhino.Input.Custom;
using Motorsport = Pachyderm_Acoustic.Motorsport_Operating_State;

namespace Pachyderm_Acoustic.UI
{
    public partial class Motorsports_LineSource_Command
    {
        private static int MotorsportChoice(string prompt, string[] choices, int defaultIndex = 0)
        {
            using (var input = new GetOption())
            {
                input.SetCommandPrompt(prompt + " (Enter: " + choices[defaultIndex] + ")");
                int[] options = choices.Select(x => input.AddOption(x)).ToArray();
                input.AcceptNothing(true);
                var result = input.Get();
                if (result == GetResult.Nothing) return defaultIndex;
                if (result != GetResult.Option) throw new OperationCanceledException();
                return Array.IndexOf(options, input.OptionIndex());
            }
        }
        private static double MotorsportNumber(string prompt, double initial, double minimum, double maximum)
        {
            double value = initial;
            if (RhinoGet.GetNumber(prompt, true, ref value, minimum, maximum) != Result.Success) throw new OperationCanceledException();
            if (!Motorsport.Finite(value)) throw new ArgumentException("A finite number is required.");
            return value;
        }
        private static string MotorsportText(string prompt)
        {
            using (var input = new GetString())
            {
                input.SetCommandPrompt(prompt);
                if (input.GetLiteralString() != GetResult.String) throw new OperationCanceledException();
                string value = input.StringResult();
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Text must not be blank.");
                return value.Trim();
            }
        }
        private static string MotorsportValue(double value) { return value.ToString("R", CultureInfo.InvariantCulture); }
        private static string MotorsportPoint(Hare.Geometry.Point point) { return MotorsportValue(point.x) + "," + MotorsportValue(point.y) + "," + MotorsportValue(point.z); }

        private static Result RunOperatingStates(RhinoDoc doc, Curve track)
        {
            try
            {
                double length = Utilities.RCPachTools.ModelToMeters(track.GetLength());
                if (!Motorsport.Finite(length) || length <= 0) throw new ArgumentException("Track length must be positive.");
                bool drag = MotorsportChoice("Operating-state dynamics", new[] { "Circuit", "DragLaunch" }) == 1;
                if (drag && track.IsClosed) throw new ArgumentException("A drag launch needs an open curve oriented from start to finish.");
                bool shutdown = drag && MotorsportChoice("Optional shutdown: brake to rest at the curve end", new[] { "NoShutdown", "Shutdown" }) == 1;
                double lateral = MotorsportNumber("Lateral acceleration limit (g)", drag ? 1.2 : 5.5, .1, 7);
                double acceleration = MotorsportNumber("Forward acceleration limit (g)", drag ? 2 : 1.4, .01, 5);
                double braking = MotorsportNumber("Braking deceleration limit (g)", drag ? 2 : 5.5, .01, 7);
                double minimum = drag ? 0 : MotorsportNumber("Minimum curvature speed cap (km/h)", 40, 0, 200);
                double maximum = MotorsportNumber("Maximum speed cap (km/h)", drag ? 500 : 370, Math.Max(1, minimum), 1000);
                var analysis = AnalyzeTrackByLength(track, lateral, acceleration, braking, minimum, maximum, true, drag, shutdown);
                string[] states = shutdown ? new[] { "Powered", "PartLoad", "Braking", "Shutdown" } : new[] { "Powered", "PartLoad", "Braking" };
                foreach (TrackSegment segment in analysis.Segments)
                    if (drag && segment.SuggestedState == "Braking" && shutdown) segment.SuggestedState = "Shutdown";
                RhinoApp.WriteLine("Suggested states use acceleration/braking and the speed cap; a powered state is permitted at constant top speed. Override using segment numbers below.");
                for (int i = 0; i < analysis.Segments.Count; i++)
                {
                    TrackSegment segment = analysis.Segments[i];
                    RhinoApp.WriteLine($"Segment {i + 1}: {segment.Length:F2} m, {segment.AverageSpeedKph:F1} km/h, {segment.SuggestedState}");
                }
                while (true)
                {
                    int index = 0;
                    if (RhinoGet.GetInteger("Segment number to override (0 finishes)", true, ref index, 0, analysis.Segments.Count) != Result.Success) throw new OperationCanceledException();
                    if (index == 0) break;
                    analysis.Segments[index - 1].SuggestedState = states[MotorsportChoice("Operating state for segment " + index, states)];
                }
                double duration = analysis.Segments.Sum(segment => segment.OperatingLegs.Sum(leg => leg.DurationSeconds));
                if (!drag) RhinoApp.WriteLine($"Calculated lap time from the track speed profile is {duration:F2} s.");
                double passesPerHour;
                if (!drag && MotorsportChoice("Hourly individual-vehicle pass rate", new[] { "Automatic", "ExplicitPassesPerHour" }) == 0)
                {
                    int cars = 1;
                    if (RhinoGet.GetInteger("Actual number of circulating cars", true, ref cars, 1, 10000) != Result.Success) throw new OperationCanceledException();
                    double duty = MotorsportNumber("Fraction of hour circulating", 1, .000001, 1);
                    passesPerHour = cars * duty * 3600 / duration;
                }
                else passesPerHour = MotorsportNumber("Individual vehicle passes per hour (two cars per run count as two)", 1, .000001, 200000);
                bool burnout = drag && MotorsportChoice("Include a stationary burnout for each vehicle pass", new[] { "NoBurnout", "Burnout" }) == 1;
                double burnoutSeconds = 0, burnoutOffset = 0;
                Point3d burnoutLocation = track.PointAtStart;
                if (burnout)
                {
                    burnoutSeconds = MotorsportNumber("Stationary burnout duration (s)", 5, .001, 3600);
                    burnoutOffset = MotorsportNumber("Burnout start relative to launch (negative seconds; must finish by launch)", -burnoutSeconds, -36000, -burnoutSeconds);
                    if (RhinoGet.GetPoint("Pick stationary burnout source position at its actual acoustic height", false, out burnoutLocation) != Result.Success) throw new OperationCanceledException();
                }
                bool calibrated = MotorsportChoice("Vehicle spectrum model", new[] { "MeasuredByState", "CalibratedFHWA" }) == 1;
                bool thirds = MotorsportChoice("Measured unweighted per-vehicle sound power bands", new[] { "Octave", "ThirdOctave" }) == 1;
                double[] centres = thirds ? Utilities.AcousticalMath.ThirdOctaveCenters() : Utilities.AcousticalMath.OctaveCenters();
                var profiles = new Dictionary<string, Motorsport.Spectrum>();
                var requiredStates = analysis.Segments.Select(segment => segment.SuggestedState).Distinct().ToList();
                if (burnout) requiredStates.Add("Burnout");
                RhinoApp.WriteLine("Enter measured per-vehicle Lw, unweighted dB re 1 pW. Broadband pass-by dBA is not a band spectrum and is not converted to Lw.");
                var anchors = new System.Xml.Linq.XElement("FhwaCalibration");
                Motorsport.FhwaCalibration powered = null, coast = null;
                if (calibrated)
                {
                    bool useTnm30 = MotorsportChoice("FHWA baseline version", new[] { "TNM10", "TNM30" }) == 1;
                    anchors.SetAttributeValue("tnmVersion", useTnm30 ? "3.0" : "1.0");
                    int vehicle = MotorsportChoice("FHWA baseline vehicle", Enum.GetNames(typeof(FhwaBucket)), (int)FhwaBucket.Motorcycle);
                    int pavement = 1;
                    if (RhinoGet.GetInteger("FHWA pavement index (0–3)", true, ref pavement, 0, 3) != Result.Success)
                        throw new OperationCanceledException();
                    anchors.SetAttributeValue("vehicle", ((FhwaBucket)vehicle).ToString());
                    anchors.SetAttributeValue("pavement", pavement);
                    RhinoApp.WriteLine("Coast, part-load, braking and shutdown use the non-full-throttle FHWA baseline and coast corrections; stationary burnout uses its own spectrum.");
                    RhinoApp.WriteLine("Corrections hold at the nearest measured speed outside the measured range. Below 1 km/h, baseline emission uses 1 km/h.");
                    if (thirds) RhinoApp.WriteLine("The FHWA octave baseline is split equally in energy across each third-octave triplet before applying measured corrections.");
                    for (int state = 0; state < 2; state++)
                    {
                        bool fullThrottle = state == 0;
                        string condition = fullThrottle ? "FullThrottle" : "Coast";
                        var measurements = new List<KeyValuePair<double, Motorsport.Spectrum>>();
                        while (MotorsportChoice(condition + " calibration", new[] { "Done", "AddMeasurement" }) == 1)
                        {
                            double speed = MotorsportNumber(condition + " approximate measurement speed (km/h)", fullThrottle ? 100 : 80, 0, 1000);
                            var spectrum = ReadSpectrum(condition);
                            measurements.Add(new KeyValuePair<double, Motorsport.Spectrum>(speed, spectrum));
                            anchors.Add(new System.Xml.Linq.XElement("Measurement",
                                new System.Xml.Linq.XAttribute("state", condition),
                                new System.Xml.Linq.XAttribute("speedKph", MotorsportValue(speed)),
                                new System.Xml.Linq.XAttribute("name", spectrum.Name),
                                new System.Xml.Linq.XAttribute("provenance", spectrum.Provenance),
                                string.Join(";", spectrum.Levels.Select(MotorsportValue))));
                        }
                        var calibration = new Motorsport.FhwaCalibration(vehicle, pavement, fullThrottle, thirds, measurements, useTnm30);
                        if (fullThrottle) powered = calibration;
                        else coast = calibration;
                        RhinoApp.WriteLine(measurements.Count == 0 ? condition + ": uncalibrated FHWA baseline." :
                            condition + $": {measurements.Count} measurement(s), {measurements.Min(point => point.Key):F1}–{measurements.Max(point => point.Key):F1} km/h.");
                    }
                }
                foreach (string state in requiredStates)
                    if (!calibrated || state == "Burnout") profiles.Add(state, ReadSpectrum(state));

                Motorsport.Spectrum ReadSpectrum(string state)
                {
                    string name = MotorsportText(state + ": spectrum/profile name");
                    string provenance = MotorsportText(state + ": measurement provenance (vehicle, test/report/date, operating condition and sound-power method)");
                    double[] levels = new double[centres.Length];
                    for (int band = 0; band < centres.Length; band++)
                    {
                        using (var input = new GetNumber())
                        {
                            input.SetCommandPrompt(state + " / " + name + ": Lw at " + centres[band].ToString("0.##", CultureInfo.InvariantCulture) + " Hz (unweighted dB re 1 pW per vehicle)");
                            if (input.Get() != GetResult.Number) throw new OperationCanceledException();
                            levels[band] = input.Number();
                        }
                    }
                    return new Motorsport.Spectrum(name, provenance, levels);
                }
                bool coastdownDirectivity = MotorsportChoice("Where is the moving car louder?", new[] { "SameInAllDirections", "FrontRearBias" }) == 1;
                string propagation = coastdownDirectivity ? Motorsport.CoastdownPropagation : Motorsport.Propagation;
                if (coastdownDirectivity)
                    RhinoApp.WriteLine("Assumed vehicle pattern: 125 Hz octave 3 dB louder toward the front, 250 Hz octave 3 dB louder toward the rear. Other bands and stationary burnout radiate equally in all directions.");
                var trajectory = new List<Motorsport.Leg>();
                double elapsed = 0;
                foreach (TrackSegment segment in analysis.Segments)
                {
                    foreach (Motorsport.Leg leg in segment.OperatingLegs)
                    {
                        leg.StartSeconds += elapsed;
                        leg.CoastdownDirectivity = coastdownDirectivity;
                        leg.Sound = calibrated
                            ? (segment.SuggestedState == "Powered" ? powered : coast).AtSpeed(1.8 * (leg.StartSpeed + leg.EndSpeed))
                            : profiles[segment.SuggestedState];
                        trajectory.Add(leg);
                    }
                    elapsed += segment.OperatingLegs.Sum(leg => leg.DurationSeconds);
                }
                string passTimes = "", receiverResults = "";
                if (MotorsportChoice("Also evaluate timed LAFmax at microphones", new[] { "EvaluateLAFmax", "HourlyLeqOnly" }) == 0)
                {
                    RhinoApp.WriteLine(propagation);
                    passTimes = MotorsportText("Actual individual vehicle launch/pass-start times in seconds, comma-separated; repeat a time for simultaneous cars");
                    double[] starts = passTimes.Split(',').Select(value => double.Parse(value.Trim(), CultureInfo.InvariantCulture)).ToArray();
                    if (starts.Length == 0 || starts.Length > 10000 || starts.Any(value => !Motorsport.Finite(value))) throw new ArgumentException("Supply finite individual start times (up to 10000 cars).");
                    passTimes = string.Join(",", starts.Select(MotorsportValue));
                    var passes = starts.Select(start => new Motorsport.Pass { StartSeconds = start, Legs = trajectory }).ToList();
                    if (burnout) foreach (double start in starts) passes.Add(new Motorsport.Pass { StartSeconds = start + burnoutOffset, Legs = new List<Motorsport.Leg> { new Motorsport.Leg { Start = Utilities.RCPachTools.ModelPointToHare(burnoutLocation), End = Utilities.RCPachTools.ModelPointToHare(burnoutLocation), DurationSeconds = burnoutSeconds, Sound = profiles["Burnout"] } } });
                    RhinoApp.WriteLine("Timed vehicle count: " + starts.Length + ". Times are independent of hourly Leq pass rate. Pick actual microphone positions, including height; Enter finishes.");
                    var reports = new List<string>();
                    while (true)
                    {
                        using (var point = new GetPoint())
                        {
                            point.SetCommandPrompt("Actual microphone position (Enter finishes receiver evaluation)");
                            point.AcceptNothing(true);
                            var got = point.Get();
                            if (got == GetResult.Nothing) break;
                            if (got != GetResult.Point) throw new OperationCanceledException();
                            var receiver = Utilities.RCPachTools.ModelPointToHare(point.Point());
                            int reference = MotorsportChoice("Optional broadband reference check at this actual microphone", new[] { "None", "F2Reference", "OutlawReference" });
                            var result = Motorsport.Evaluate(passes, receiver);
                            string report = "Receiver_m=" + MotorsportPoint(receiver) + ";LAFmax_dBA=" + MotorsportValue(result.LAFmax) + ";Peak_s=" + MotorsportValue(result.PeakSeconds) + ";Step_s=" + MotorsportValue(result.StepSeconds) + ";Cars=" + starts.Length;
                            if (reference != 0)
                            {
                                double referenceLevel = reference == 1 ? 94 : 110;
                                report += ";Reference=" + (reference == 1 ? "F2 single car 94 dBA LAFmax at 60 ft (18.288 m), likely powered" : "Outlaw drag run 110 dBA LAFmax at 100 ft (30.48 m)") + ";Difference_dB=" + MotorsportValue(result.LAFmax - referenceLevel);
                                RhinoApp.WriteLine("Reference-only comparison: selected microphone geometry, vehicle count, state and timing must match the measurement. No calibration or spectrum inference is performed.");
                            }
                            reports.Add(report);
                            RhinoApp.WriteLine(report);
                        }
                    }
                    receiverResults = string.Join("\n", reports);
                }
                string calibrationData = calibrated ? anchors.ToString(System.Xml.Linq.SaveOptions.DisableFormatting) : null;
                Guid cluster = Guid.NewGuid();
                var ids = new List<Guid>();
                Action<Rhino.DocObjects.RhinoObject, Motorsport.Spectrum, string, double[]> tag = (obj, profile, state, levels) =>
                {
                    obj.Attributes.Name = "Acoustical Source";
                    obj.Geometry.SetUserString("SWL", Utilities.PachTools.EncodeSourcePower(levels));
                    obj.Geometry.SetUserString("Phase", string.Join(";", Enumerable.Repeat("0", levels.Length)));
                    obj.Geometry.SetUserString("Cluster", cluster.ToString());
                    obj.Geometry.SetUserString("Motorsport_Model", calibrated ? "CalibratedFHWA_v1" : "OperatingStateSpectra_v1");
                    if (calibrated) obj.Geometry.SetUserString("Motorsport_FhwaCalibration", calibrationData);
                    obj.Geometry.SetUserString("Motorsport_State", state);
                    obj.Geometry.SetUserString("Motorsport_Profile", profile.Name);
                    obj.Geometry.SetUserString("Motorsport_Provenance", profile.Provenance);
                    obj.Geometry.SetUserString("Motorsport_PerVehicleLw", Utilities.PachTools.EncodeSourcePower(profile.Levels));
                    obj.Geometry.SetUserString("Motorsport_Bands", thirds ? "ThirdOctave_50Hz_10kHz" : "Octave_63Hz_8kHz");
                    obj.Geometry.SetUserString("Motorsport_LevelUnits", "PerVehicleLw: unweighted dB re 1 pW; SWL: hourly equivalent dB re 1 pW/m for curves, dB re 1 pW for points");
                    obj.Geometry.SetUserString("Motorsport_Dynamics", drag ? (shutdown ? "DragLaunchFromRest_StopAtEnd" : "DragLaunchFromRest") : "Circuit");
                    obj.Geometry.SetUserString("PassesPerHour", MotorsportValue(passesPerHour));
                    obj.Geometry.SetUserString("LapTime_s", MotorsportValue(duration));
                    obj.Geometry.SetUserString("Motorsport_IndividualStartTimes_s", passTimes);
                    obj.Geometry.SetUserString("Motorsport_ReceiverResults", receiverResults);
                    obj.Geometry.SetUserString("Motorsport_Propagation", propagation);
                    doc.Objects.ModifyAttributes(obj, obj.Attributes, true);
                    SourceConduit.Instance.SetSource(obj);
                };
                for (int i = 0; i < analysis.Segments.Count; i++)
                {
                    TrackSegment segment = analysis.Segments[i];
                    using (Curve curve = track.Trim(segment.StartT, segment.EndT))
                    {
                        if (curve == null) throw new ArgumentException("Cannot trim operating-state segment " + (i + 1));
                        double seconds = segment.OperatingLegs.Sum(leg => leg.DurationSeconds);
                        double metres = Utilities.RCPachTools.ModelToMeters(curve.GetLength());
                        Motorsport.Spectrum profile = segment.OperatingLegs[0].Sound;
                        if (calibrated) profile = Motorsport.TraversalAverage(segment.OperatingLegs);
                        double[] lineLevels = Motorsport.LineLevels(profile, passesPerHour, seconds, metres);
                        Guid id = doc.Objects.AddCurve(curve);
                        var obj = doc.Objects.Find(id);
                        if (obj == null) throw new ArgumentException("Cannot create operating-state segment " + (i + 1));
                        obj.Geometry.SetUserString("SourceType", "FIA_Track_Segment");
                        obj.Geometry.SetUserString("SegmentSpeed", segment.AverageSpeedKph.ToString("F0"));
                        obj.Geometry.SetUserString("FullThrottle", (segment.SuggestedState == "Powered").ToString());
                        obj.Geometry.SetUserString("SegLen_m", MotorsportValue(metres));
                        obj.Geometry.SetUserString("Motorsport_Traversal_s", MotorsportValue(seconds));
                        obj.Geometry.SetUserString("Motorsport_Segment", (i + 1).ToString(CultureInfo.InvariantCulture));
                        obj.Geometry.SetUserString("Motorsport_TrajectoryFormat", "Each line: start_s;duration_s;startSpeed_mps;endSpeed_mps;startXYZ_m;endXYZ_m");
                        obj.Geometry.SetUserString("Motorsport_Trajectory", string.Join("\n", segment.OperatingLegs.Select(leg => MotorsportValue(leg.StartSeconds) + ";" + MotorsportValue(leg.DurationSeconds) + ";" + MotorsportValue(leg.StartSpeed) + ";" + MotorsportValue(leg.EndSpeed) + ";" + MotorsportPoint(leg.Start) + ";" + MotorsportPoint(leg.End))));
                        if (coastdownDirectivity)
                            obj.Geometry.SetUserString(Environment.LineSource.Coastdown.MetadataKey, Environment.LineSource.Coastdown.Preset);
                        tag(obj, profile, segment.SuggestedState, lineLevels);
                        ids.Add(id);
                    }
                }
                if (burnout)
                {
                    Guid id = doc.Objects.AddPoint(burnoutLocation);
                    var obj = doc.Objects.Find(id);
                    if (obj == null) throw new ArgumentException("Cannot create stationary burnout source.");
                    obj.Geometry.SetUserString("SourceType", "0");
                    obj.Geometry.SetUserString("Motorsport_Duration_s", MotorsportValue(burnoutSeconds));
                    obj.Geometry.SetUserString("Motorsport_StartRelativeToLaunch_s", MotorsportValue(burnoutOffset));
                    tag(obj, profiles["Burnout"], "Burnout", Motorsport.StationaryLevels(profiles["Burnout"], passesPerHour, burnoutSeconds));
                    ids.Add(id);
                }
                if (ids.Count > 0) doc.Groups.Add(ids);
                RhinoApp.WriteLine($"Operating-state hourly Leq sources created: {analysis.Segments.Count} segments; traversal {duration:F3} s; {passesPerHour:F3} individual passes/hour.");
                RhinoApp.WriteLine("Saved SWL is hourly equivalent source power for normal propagation simulations. Timed LAFmax above uses per-vehicle spectra and explicit pass times, independent of Leq.");
                doc.Views.Redraw();
                return Result.Success;
            }
            catch (OperationCanceledException) { return Result.Cancel; }
            catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
            {
                RhinoApp.WriteLine("Operating-state source: " + error.Message);
                return Result.Failure;
            }
        }
    }
}

