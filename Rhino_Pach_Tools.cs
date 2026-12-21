using Pachyderm_Acoustic.Environment;
using Pachyderm_Acoustic.UI;
using Rhino.Commands;
using Rhino.DocObjects;
using Rhino.Geometry;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Pachyderm_Acoustic
{
    namespace Utilities
    {
        public class RCPachTools : PachTools
        {
            /// <summary>Read the layer attributes used by both geometrical scene builders.</summary>
            public static Environment.Material Material_From_Layer(Rhino.DocObjects.Layer layer, double rho, double soundSpeed, out double[] scattering, out double[] transmission)
            {
                double[] Abs = new double[8];
                scattering = new double[8];
                transmission = new double[8];
                string AcousticsData = layer.GetUserString("Acoustics");
                if (!string.IsNullOrEmpty(AcousticsData))
                    DecodeAcoustics(AcousticsData, ref Abs, ref scattering, ref transmission);
                string type = layer.GetUserString("ABSType");
                bool buildup = type == "Buildup" || type == "Buildup_Finite";
                bool withTransmission = buildup ? layer.GetUserString("BuildUp_Transmission") == "yes" : !string.IsNullOrEmpty(layer.GetUserString("Transmission"));
                Environment.Material material;
                if (buildup)
                {
                    List<AbsorptionModels.ABS_Layer> layers = (layer.GetUserString("BuildUp") ?? layer.GetUserString("Buildup")).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(AbsorptionModels.ABS_Layer.LayerFromCode).ToList();
                    if (withTransmission && type == "Buildup_Finite")
                    {
                        double x = double.Parse(layer.GetUserString("BuildUp_X"), CultureInfo.InvariantCulture);
                        double y = double.Parse(layer.GetUserString("BuildUp_Y"), CultureInfo.InvariantCulture);
                        material = new Smart_Material(true, layers, 44100, rho, soundSpeed, new Smart_Material.Finite_Field_Impedance(x, y, soundSpeed, rho), .1);
                    }
                    else material = new Smart_Material(withTransmission, layers, 44100, rho, soundSpeed);
                    if (withTransmission)
                    {
                        Smart_Material smart = (Smart_Material)material;
                        bool thirdOctave = DecodeTransmissionLoss(layer.GetUserString("Transmission")).Length == 24;
                        transmission = smart.Transmission_Coefficients(thirdOctave);
                    }
                }
                else
                {
                    if (withTransmission)
                    {
                        double[] tau = DecodeTransmissionLoss(layer.GetUserString("Transmission")).Select(tl => Math.Pow(10, -tl / 10)).ToArray();
                        transmission = new double[Abs.Length];
                        for (int band = 0; band < Abs.Length; band++)
                        {
                            double t = tau.Length == Abs.Length ? tau[band] : Abs.Length == 24 ? tau[band / 3] : (tau[3 * band] + tau[3 * band + 1] + tau[3 * band + 2]) / 3;
                            Abs[band] = Math.Max(0, Abs[band] - t);
                            double surviving = 1 - Abs[band];
                            transmission[band] = surviving != 0 ? t / surviving : 0;
                        }
                    }
                    material = new Basic_Material(Abs);
                }
                return material;
            }

            ///// <summary>
            ///// Shorthand tool used to run a simulation.
            ///// </summary>
            ///// <param name="Sim">the simulation to run...</param>
            ///// <returns>the completed simulation...</returns>
            //public static Simulation_Type RunSimulation(Simulation_Type Sim)
            //{
            //    UI.PachydermAc_PlugIn plugin = UI.PachydermAc_PlugIn.Instance;
            //    UI.Pach_RunSim_Command command = UI.Pach_RunSim_Command.Instance;
            //    if (command == null) { return null; }
            //    command.Reset();
            //    command.Sim = Sim;
            //    Rhino.RhinoApp.RunScript("Run_Simulation", false);
            //    return command.Sim;
            //}

            public static async Task<Simulation_Type> RunSimulation(Simulation_Type Sim, bool needfeedback = true)
            {
                System.Diagnostics.Process P = System.Diagnostics.Process.GetCurrentProcess();

                switch (PachydermAc_PlugIn.Instance.TaskPriority)
                {
                    case 0:
                        {
                            P.PriorityClass = System.Diagnostics.ProcessPriorityClass.High;
                            break;
                        }
                    case 1:
                        {
                            P.PriorityClass = System.Diagnostics.ProcessPriorityClass.AboveNormal;
                            break;
                        }
                    case 2:
                        {
                            P.PriorityClass = System.Diagnostics.ProcessPriorityClass.Normal;
                            break;
                        }
                    default:
                        {
                            P.PriorityClass = System.Diagnostics.ProcessPriorityClass.Normal;
                            break;
                        }
                }

                Rhino.ApplicationSettings.FileSettings.AutoSaveEnabled = false;

                try
                {
                    if (Sim != null)
                    {
                        Sim.Begin();
                        Rhino.RhinoApp.SetCommandPrompt(string.Format("Initiating {0} Calculation...", Sim.Sim_Type()));
                        do
                        {
                            //if (CancelCalc)
                            //{
                            //    //Sim.Abort_Calculation();
                            //    CommandResult = Result.Cancel;
                            //    Rhino.ApplicationSettings.FileSettings.AutoSaveEnabled = true;
                            //    return CommandResult;
                            //}
                            if (!needfeedback) System.Threading.Thread.Sleep(3000);
                            else
                            {
                                await Task.Delay(3000);
                                Rhino.RhinoApp.SetCommandPrompt(Sim.ProgressMsg());
                            }
                        } while (Sim.ThreadState() != System.Threading.ThreadState.Stopped);

                        Sim.Combine_ThreadLocal_Results();
                        do
                        {
                            System.Threading.Thread.Sleep(3000);
                            if (Sim.ThreadState() != System.Threading.ThreadState.Running)
                            {
                                break;
                            }
                            if (needfeedback) Rhino.RhinoApp.SetCommandPrompt(Sim.ProgressMsg());
                        } while (true);
                    }

                    return Sim;
                }
                finally
                {
                    Rhino.ApplicationSettings.FileSettings.AutoSaveEnabled = true;
                    Rhino.RhinoDoc.ActiveDoc.Views.RedrawEnabled = true;
                    P.PriorityClass = System.Diagnostics.ProcessPriorityClass.Normal;
                }
            }

            /// <summary>
            /// Tool used for debug of voxel grids and bounding boxes.
            /// </summary>
            /// <param name="MinPt"></param>
            /// <param name="MaxPt"></param>
            public static void AddBox(Point3d MinPt, Point3d MaxPt)
            {
                Rhino.RhinoDoc.ActiveDoc.Objects.AddBrep((new BoundingBox(MinPt, MaxPt)).ToBrep());
            }

            /// <summary>
            /// Shorthand tool to obtain Rhino_Scene object.
            /// </summary>
            /// <param nam``e="Rel_Humidity">in percent</param>
            /// <param name="AirTempC">in degrees C.</param>
            /// <param name="AirPressurePa">in hectopascals (hPa); parameter name retained for compatibility.</param>
            /// <param name="AirAttenMethod"></param>
            /// <param name="EdgeFreq">Use edge frequency correction?</param>
            /// <returns></returns>
            public static Environment.RhCommon_Scene GetNURBSScene(double RelHumidity, double AirTempC, double AirPressurePa, int AirAttenMethod, bool EdgeFreq)
            {
                Rhino.DocObjects.ObjectEnumeratorSettings settings = new Rhino.DocObjects.ObjectEnumeratorSettings();
                settings.DeletedObjects = false;
                settings.HiddenObjects = false;
                settings.LockedObjects = true;
                settings.NormalObjects = true;
                settings.VisibleFilter = true;
                settings.ObjectTypeFilter = Rhino.DocObjects.ObjectType.Brep | Rhino.DocObjects.ObjectType.Surface | Rhino.DocObjects.ObjectType.Extrusion;
                List<Rhino.DocObjects.RhinoObject> RC_List = new List<Rhino.DocObjects.RhinoObject>();
                foreach (Rhino.DocObjects.RhinoObject RHobj in Rhino.RhinoDoc.ActiveDoc.Objects.GetObjectList(settings))
                {
                    if (RHobj.ObjectType == Rhino.DocObjects.ObjectType.Brep || RHobj.ObjectType == Rhino.DocObjects.ObjectType.Surface || RHobj.ObjectType == Rhino.DocObjects.ObjectType.Extrusion)
                    {
                        RC_List.Add(RHobj);
                    }
                }
                if (RC_List.Count != 0)
                {
                    Environment.Foliage_Field foliage = UI.FoliageConduit.BuildField(RC_List);
                    return foliage == null ? new Environment.RhCommon_Scene(RC_List, AirTempC, RelHumidity, AirPressurePa, AirAttenMethod, EdgeFreq, false) : new Environment.RhCommon_FoliageScene(RC_List, AirTempC, RelHumidity, AirPressurePa, AirAttenMethod, EdgeFreq, false, foliage);
                }
                return null;
            }

            /// <summary>
            /// Shorthand tool to obtain Polygon_Scene object.
            /// </summary>
            /// <param name="Rel_Humidity">in percent</param>
            /// <param name="AirTempC">in degrees C.</param>
            /// <param name="AirPressurePa">in hectopascals (hPa); parameter name retained for compatibility.</param>
            /// <param name="AirAttenMethod"></param>
            /// <param name="EdgeFreq">Use edge frequency correction?</param>
            /// <returns></returns>
            public static Environment.Polygon_Scene Get_Poly_Scene(double Rel_Humidity, bool edges, double AirTempC, double AirPressurePa, int AirAttenMethod, bool EdgeFreq)
            {
                return Get_Poly_Scene(Get_Poly_Scene_Objects(Rhino.RhinoDoc.ActiveDoc), Rel_Humidity, edges,
                    AirTempC, AirPressurePa, AirAttenMethod, EdgeFreq);
            }

            internal static List<Rhino.DocObjects.RhinoObject> Get_Poly_Scene_Objects(Rhino.RhinoDoc doc)
            {
                Rhino.DocObjects.ObjectEnumeratorSettings settings = new Rhino.DocObjects.ObjectEnumeratorSettings();
                settings.DeletedObjects = false;
                settings.HiddenObjects = false;
                settings.LockedObjects = true;
                settings.NormalObjects = true;
                settings.VisibleFilter = true;
                settings.ObjectTypeFilter = Rhino.DocObjects.ObjectType.Brep | Rhino.DocObjects.ObjectType.Surface | Rhino.DocObjects.ObjectType.Extrusion;
                List<Rhino.DocObjects.RhinoObject> RC_List = new List<Rhino.DocObjects.RhinoObject>();
                foreach (Rhino.DocObjects.RhinoObject RHobj in doc.Objects.GetObjectList(settings))
                {
                    if (RHobj.ObjectType == Rhino.DocObjects.ObjectType.Brep || RHobj.ObjectType == Rhino.DocObjects.ObjectType.Surface || RHobj.ObjectType == Rhino.DocObjects.ObjectType.Extrusion)
                    {
                        RC_List.Add(RHobj);
                    }
                }
                return RC_List;
            }

            internal static Environment.Polygon_Scene Get_Poly_Scene(List<Rhino.DocObjects.RhinoObject> RC_List,
                double Rel_Humidity, bool edges, double AirTempC, double AirPressurePa, int AirAttenMethod, bool EdgeFreq)
            {
                if (RC_List.Count != 0)
                {
                    Environment.Foliage_Field foliage = UI.FoliageConduit.BuildField(RC_List);
                    return foliage == null ? new Environment.RhCommon_PolygonScene(RC_List, edges, AirTempC, Rel_Humidity, AirPressurePa, AirAttenMethod, EdgeFreq, false) : new Environment.RhCommon_FoliagePolygonScene(RC_List, edges, AirTempC, Rel_Humidity, AirPressurePa, AirAttenMethod, EdgeFreq, false, foliage);
                }
                return null;
            }

            public static void PlotHareTopology(Pachyderm_Acoustic.Environment.Polygon_Scene S)
            {
                PlotHareTopology(S.Hare_Data);
            }

            public static void PlotHareTopology(Hare.Geometry.Topology T)
            {
                Mesh m_RhinoMesh = HareMeshToModel(T, true);
                m_RhinoMesh.FaceNormals.ComputeFaceNormals();
                m_RhinoMesh.Normals.ComputeNormals();
                Rhino.RhinoDoc.ActiveDoc.Objects.Add(m_RhinoMesh);
            }

            /// <summary>Converts a simulation mesh in meters to document coordinates.</summary>
            public static Mesh HareMeshToModel(Hare.Geometry.Topology T, bool welded)
            {
                Mesh model = HaretoRhinoMesh(T, welded);
                model.Transform(Transform.Scale(Point3d.Origin, MetersToModelScale));
                return model;
            }

            /// <summary>Changes mesh type only; coordinates and units are preserved.</summary>
            public static Hare.Geometry.Topology RhinotoHareMesh(Mesh M)
            {
                Hare.Geometry.Point[][] polys = new Hare.Geometry.Point[M.Faces.Count][];

                for (int i = 0; i < M.Faces.Count; i++)
                {
                    Hare.Geometry.Point[] pts;
                    if (M.Faces[i].IsTriangle)
                    {
                        pts = new Hare.Geometry.Point[3];
                        pts[0] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].A));
                        pts[1] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].B));
                        pts[2] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].C));
                    }
                    else
                    {
                        pts = new Hare.Geometry.Point[4];
                        pts[0] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].A));
                        pts[1] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].B));
                        pts[2] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].C));
                        pts[3] = RPttoHPt(M.Vertices.Point3dAt(M.Faces[i].D));
                    }
                    polys[i] = pts;
                }

                Hare.Geometry.Topology HM = new Hare.Geometry.Topology(polys);
                HM.Finish_Topology(new List<Hare.Geometry.Point>());
                return HM;
            }

            public static Mesh HaretoRhinoMesh(Hare.Geometry.Topology T, bool welded)
            {
                Mesh m_RhinoMesh = new Mesh();
                m_RhinoMesh.Vertices.UseDoublePrecisionVertices = true;
                int ct = 0;

                if (welded)
                {
                    for (int j = 0; j < T.Vertex_Count; j++)
                    {
                        m_RhinoMesh.Vertices.Add(Utilities.RCPachTools.HPttoRPt(T[j]));
                    }
                    for (int j = 0; j < T.Polygon_Count; j++)
                    {
                        if (T.Polys[j].Points.Count() == 3)
                        {
                            m_RhinoMesh.Faces.AddFace(T.Polys[j].Points[0].index, T.Polys[j].Points[1].index, T.Polys[j].Points[2].index);
                        }
                        else if (T.Polys[j].Points.Count() == 4)
                        {
                            m_RhinoMesh.Faces.AddFace(T.Polys[j].Points[0].index, T.Polys[j].Points[1].index, T.Polys[j].Points[2].index, T.Polys[j].Points[3].index);
                        }
                        else
                        {
                            throw new InvalidDataException("Faces of more than 4 vertices not supported...");
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < T.Polygon_Count; i++)
                    {
                        Hare.Geometry.Point[] Pt = T.Polygon_Vertices(i);
                        int[] F = new int[T.Polys[i].VertextCT];
                        for (int j = 0; j < T.Polys[i].VertextCT; j++)
                        {
                            m_RhinoMesh.Vertices.Add(HPttoRPt(Pt[j]));
                            F[j] = ct;
                            ct++;
                        }
                        if (F.Length == 3)
                        {
                            m_RhinoMesh.Faces.AddFace(F[2], F[1], F[0]);
                        }
                        else
                        {
                            m_RhinoMesh.Faces.AddFace(F[2], F[1], F[0], F[3]);
                        }
                    }
                }
                m_RhinoMesh.Normals.ComputeNormals();

                return m_RhinoMesh;
            }

            /// <summary>
            /// Shorthand tool for map mesh objects.
            /// </summary>
            /// <param name="Map_Srf">A NURBS surface to mesh.</param>
            /// <param name="Increment">the maximum dimension between vertices, in document units.</param>
            /// <returns>the map mesh object.</returns>
            public static Mesh Create_Map_Mesh(IEnumerable<Brep> Map_Srf, double Increment)
            {
                Mesh Map_Mesh = new Mesh();
                MeshingParameters mp = new MeshingParameters();
                mp.MaximumEdgeLength = Increment;
                mp.MinimumEdgeLength = Increment;
                mp.SimplePlanes = false;
                mp.JaggedSeams = false;
                Brep[] Srfs = Map_Srf.ToArray<Brep>();
                for (int i = 0; i < Map_Srf.ToArray<Brep>().Length; i++)
                {
                    Mesh m = Rhino.Geometry.Mesh.CreateFromBrep(Srfs[i], mp)[0];
                    Point3d pt;
                    double s, t;
                    ComponentIndex ci;
                    Vector3d Snormal;
                    Srfs[i].ClosestPoint(m.Vertices[m.Vertices.Count() / 2], out pt, out ci, out s, out t, 1.0f, out Snormal);
                    Vector3d Mnormal = m.Normals[m.Vertices.Count() / 2];
                    if ((Snormal.X * Mnormal.X + Snormal.Y * Mnormal.Y + Snormal.Z * Mnormal.Z) < 0) m.Flip(true, true, true);
                    Map_Mesh.Append(m);
                }

                return Map_Mesh;
            }

            /// <summary>
            /// Sets materials for an object by object.
            /// </summary>
            /// <param name="ID">object GUID (UUID)</param>
            /// <param name="Abs">0 to 100</param>
            /// <param name="Scat">0 to 100</param>
            /// <param name="Trans">0 to 100</param>
            /// <returns></returns>
            public static bool Material_SetByObject(Guid ID, int[] Abs, int[] Scat, int[] Trans)
            {
                Rhino.DocObjects.RhinoObject obj = Rhino.RhinoDoc.ActiveDoc.Objects.Find(ID);
                obj.Geometry.SetUserString("Acoustics_User", "yes");
                string MaterialCode = RCPachTools.EncodeAcoustics(Abs, Scat, Trans);
                bool result = obj.Geometry.SetUserString("Acoustics", MaterialCode);
                return result;
            }

            /// <summary>
            /// Sets materials for an object by layer.
            /// </summary>
            /// <param name="ID">object GUID (UUID)</param>
            /// <returns></returns>
            public static bool Material_SetObjectToLayer(Guid ID)
            {
                Rhino.DocObjects.RhinoObject obj = Rhino.RhinoDoc.ActiveDoc.Objects.Find(ID);
                bool result = obj.Geometry.SetUserString("Acoustics_User", "no");
                Rhino.RhinoDoc.ActiveDoc.Objects.ModifyAttributes(obj, obj.Attributes, true);
                return result;
            }

            /// <summary>
            /// Sets the material association for a layer.
            /// </summary>
            /// <param name="LayerName"></param>
            /// <param name="Abs">0 to 100</param>
            /// <param name="Scat">0 to 100</param>
            /// <returns></returns>
            public static bool Material_SetLayer(string LayerName, int[] Abs, int[] Scat, int[] Trans = null)
            {
                int layer_index = Rhino.RhinoDoc.ActiveDoc.Layers.FindName(LayerName).Index;
                Rhino.DocObjects.Layer layer = Rhino.RhinoDoc.ActiveDoc.Layers[layer_index];
                layer.SetUserString("Acoustics", RCPachTools.EncodeAcoustics(Abs, Scat, Trans));
                return Rhino.RhinoDoc.ActiveDoc.Layers.Modify(layer, layer_index, false);
            }

            /// <summary>
            /// Sets the material association for a layer.
            /// </summary>
            /// <param name="LayerIndex"></param>
            /// <param name="Abs">0 to 100</param>
            /// <param name="Scat">0 to 100</param>
            /// <returns></returns>
            public static bool Material_SetLayer(int LayerIndex, int[] Abs, int[] Scat, int[] Trans, bool TL = false)
            {
                Rhino.DocObjects.Layer layer = Rhino.RhinoDoc.ActiveDoc.Layers[LayerIndex];
                layer.SetUserString("ABSType", "");
                layer.SetUserString("Acoustics", RCPachTools.EncodeAcoustics(Abs, Scat, Trans));
                return Rhino.RhinoDoc.ActiveDoc.Layers.Modify(layer, LayerIndex, false);
            }

            /// <summary>
            /// Obtain source objects already in model.
            /// </summary>
            /// <returns></returns>
            public static Hare.Geometry.Point[] GetSource()
            {
                UI.PachydermAc_PlugIn p = UI.PachydermAc_PlugIn.Instance;
                Hare.Geometry.Point[] SPT;
                p.SourceOrigin(out SPT);
                return SPT;
            }

            /// <summary>
            /// Obtain source objects already in model.
            /// </summary>
            /// <returns></returns>
            public static Source[] GetSource(int No_of_Rays)
            {
                UI.PachydermAc_PlugIn p = UI.PachydermAc_PlugIn.Instance;
                Source[] Srcs;
                p.Source(out Srcs);
                return Srcs;
            }


            /// <summary>
            /// Add two points together.    `
            /// </summary>
            /// <param name="PT"></param>
            /// <param name="PT2"></param>
            /// <returns></returns>
            public static Point3d AddPTPT(Point3d PT, Point3d PT2)
            {
                return new Point3d(PT.X + PT2.X, PT.Y + PT2.Y, PT.Z + PT2.Z);
            }

            /// <summary>
            /// Add two points together.
            /// </summary>
            /// <param name="PT"></param>
            /// <param name="PT2"></param>
            /// <returns></returns>
            public static Point3d AddPTPT(Point3f PT, Point3d PT2)
            {
                return new Point3d(PT.X + PT2.X, PT.Y + PT2.Y, PT.Z + PT2.Z);
            }

            /// <summary>
            /// Add two points together.
            /// </summary>
            /// <param name="PT"></param>
            /// <param name="PT2"></param>
            /// <returns></returns>
            public static Point3d AddPTPT(Point3d PT, Vector3d PT2)
            {
                return new Point3d(PT.X + PT2.X, PT.Y + PT2.Y, PT.Z + PT2.Z);
            }

            /// <summary>
            /// Add two points together.
            /// </summary>
            /// <param name="PT"></param>
            /// <param name="PT2"></param>
            /// <returns></returns>
            public static Point3d AddPTPT(Point3f PT, Vector3d PT2)
            {
                return new Point3d(PT.X + PT2.X, PT.Y + PT2.Y, PT.Z + PT2.Z);
            }

            /// <summary>
            /// Convenient Point3d cast.
            /// </summary>
            /// <param name="PT"></param>
            /// <returns></returns>
            public static Point3d castPoint3d(Point3f PT)
            {
                return new Point3d(PT.X, PT.Y, PT.Z);
            }

            /// <summary>
            /// Obtain receiver objects already in model.
            /// </summary>
            /// <returns></returns>
            public static List<Hare.Geometry.Point> GetReceivers()
            {
                UI.PachydermAc_PlugIn p = UI.PachydermAc_PlugIn.Instance;
                List<Hare.Geometry.Point> RPT;
                p.Receiver(out RPT);

                return RPT;
            }

            /// <summary>
            /// Easily constructs a receiver bank from custom data. Hard codes sample resolution of simulation to 1000 samples per second.
            /// </summary>
            /// <param name="ReceiverLocations">enumerable of receiver pts.</param>
            /// <param name="SrcLocations">enumerable of source pts.</param>
            /// <param name="No_of_Rays">number of rays</param>
            /// <param name="CutOffTime">number of milliseconds in simulation</param>
            /// <param name="Typ">0 for stationary, 1 for variable.</param>
            /// <param name="Sc">Scene object contains air attenuation, and speed of sound.</param>
            /// <returns></returns>
            public static List<Receiver_Bank> GetReceivers(IEnumerable<Hare.Geometry.Point> ReceiverLocations, IEnumerable<Source> Srcs, int No_of_Rays, int CutOffTime, int Typ, Scene Sc)
            {
                Receiver_Bank.Type RecType;
                switch (Typ)
                {
                    case 0:
                        RecType = Receiver_Bank.Type.Stationary;
                        break;
                    case 1:
                        RecType = Receiver_Bank.Type.Variable;
                        break;
                    default:
                        RecType = Receiver_Bank.Type.Stationary;
                        break;
                }

                List<Receiver_Bank> R = new List<Receiver_Bank>();

                for (int i = 0; i < Srcs.Count<Source>(); i++)
                {
                    R.Add(new Receiver_Bank(ReceiverLocations, (Srcs.ElementAt<Source>(i)), Sc, 1000, CutOffTime, RecType, false));
                }

                return R;
            }

            /// <summary>
            /// Easily constructs a receiver bank from custom data.
            /// </summary>
            /// <param name="ReceiverLocations">enumerable of receiver pts.</param>
            /// <param name="SrcLocations">enumerable of source pts.</param>
            /// <param name="No_of_Rays">number of rays</param>
            /// <param name="CutOffTime">number of milliseconds in simulation</param>
            /// <param name="Typ">0 for stationary, 1 for variable.</param>
            /// <param name="Sc">Scene object contains air attenuation, and speed of sound.</param>
            /// <returns></returns>
            public static List<Receiver_Bank> GetReceivers(IEnumerable<Hare.Geometry.Point> ReceiverLocations, IEnumerable<Source> Srcs, int No_of_Rays, int CutOffTime, int Typ, Scene Sc, int sample_rate)
            {
                Receiver_Bank.Type RecType;
                switch (Typ)
                {
                    case 0:
                        RecType = Receiver_Bank.Type.Stationary;
                        break;
                    case 1:
                        RecType = Receiver_Bank.Type.Variable;
                        break;
                    default:
                        RecType = Receiver_Bank.Type.Stationary;
                        break;
                }

                List<Receiver_Bank> R = new List<Receiver_Bank>();

                for (int i = 0; i < Srcs.Count<Source>(); i++)
                {
                    R.Add(new Receiver_Bank(ReceiverLocations, Srcs.ElementAt<Source>(i), Sc, sample_rate, CutOffTime, RecType, false));
                }

                return R;
            }

            /// <summary>
            /// Creates color map mesh from user defined parameters and a data set.
            /// </summary>
            /// <param name="mesh">the mesh to use for parameter mapping.</param>
            /// <param name="scale_enum">an integer indicating which color scale to use.</param>
            /// <param name="Values">the list of values calculated for each point.</param>
            /// <param name="LBound">the lower bound of the scale.</param>
            /// <param name="UBound">the upper bound of the scale.</param>
            /// <returns>the colored map.</returns>
            public static string CreateMap(Mesh mesh, int scale_enum, double[] Values, double LBound, double UBound)
            {
                double H_OFFSET;
                double H_BREADTH;
                double S_OFFSET;
                double S_BREADTH;
                double V_OFFSET;
                double V_BREADTH;

                if (Values.Length != mesh.Vertices.Count) return System.Guid.Empty.ToString();

                Pach_Graphics.HSV_colorscale c_scale;

                System.Drawing.Color[] Colors;
                switch (scale_enum)
                {
                    case 0:
                        H_OFFSET = 0;
                        H_BREADTH = 4.0 / 3.0;
                        S_OFFSET = 1;
                        S_BREADTH = 0;
                        V_OFFSET = 1;
                        V_BREADTH = 0;
                        c_scale = new Pach_Graphics.HSV_colorscale(1, 1, H_OFFSET, H_BREADTH, S_OFFSET, S_BREADTH, V_OFFSET, V_BREADTH, false, 24);
                        break;
                    case 1:
                        Colors = new System.Drawing.Color[2];
                        H_OFFSET = 0;
                        H_BREADTH = 1.0 / 3.0;
                        S_OFFSET = 1;
                        S_BREADTH = 0;
                        V_OFFSET = 1;
                        V_BREADTH = 0;
                        c_scale = new Pach_Graphics.HSV_colorscale(1, 1, H_OFFSET, H_BREADTH, S_OFFSET, S_BREADTH, V_OFFSET, V_BREADTH, false, 12);
                        break;
                    case 2:
                        Colors = new System.Drawing.Color[2];
                        H_OFFSET = Math.PI / 3.0;
                        H_BREADTH = 1.0 / 3.0;
                        S_OFFSET = 1;
                        S_BREADTH = 0;
                        V_OFFSET = 1;
                        V_BREADTH = 0;
                        c_scale = new Pach_Graphics.HSV_colorscale(1, 1, H_OFFSET, H_BREADTH, S_OFFSET, S_BREADTH, V_OFFSET, V_BREADTH, false, 12);
                        break;
                    case 3:
                        Colors = new System.Drawing.Color[2];
                        H_OFFSET = 0;
                        H_BREADTH = -2.0 / 3.0;
                        S_OFFSET = 1;
                        S_BREADTH = 0;
                        V_OFFSET = 1;
                        V_BREADTH = 0;
                        c_scale = new Pach_Graphics.HSV_colorscale(1, 1, H_OFFSET, H_BREADTH, S_OFFSET, S_BREADTH, V_OFFSET, V_BREADTH, false, 12);
                        break;
                    case 4:
                        H_OFFSET = 0;
                        H_BREADTH = 0;
                        S_OFFSET = 0;
                        S_BREADTH = 0;
                        V_OFFSET = 1;
                        V_BREADTH = -1;
                        c_scale = new Pach_Graphics.HSV_colorscale(1, 1, H_OFFSET, H_BREADTH, S_OFFSET, S_BREADTH, V_OFFSET, V_BREADTH, false, 12);
                        break;
                    default:
                        Rhino.RhinoApp.WriteLine("Whoops... Color selection invalid... Most obnoxious color imaginable substituted!");
                        Colors = new System.Drawing.Color[2];
                        H_OFFSET = 2.0 * Math.PI / 3;
                        H_BREADTH = 0;
                        S_OFFSET = 1;
                        S_BREADTH = -1;
                        V_OFFSET = 1;
                        V_BREADTH = 0;
                        c_scale = new Pach_Graphics.HSV_colorscale(1, 1, H_OFFSET, H_BREADTH, S_OFFSET, S_BREADTH, V_OFFSET, V_BREADTH, false, 12);
                        break;
                }

                double Scale_Breadth = UBound - LBound;

                for (int i = 0; i < Values.Length; i++)
                {
                    Eto.Drawing.Color color = c_scale.GetValue(Values[i], LBound, UBound);
                    mesh.VertexColors.SetColor(i, color.Rb, color.Gb, color.Bb);
                }

                return Rhino.RhinoDoc.ActiveDoc.Objects.AddMesh(mesh).ToString();
            }

            /// <summary>
            /// Adds dataset to the custom mapping control.
            /// </summary>
            /// <param name="Title">the alias for the dataset.</param>
            /// <param name="Values">the calculated values for each point.</param>
            /// <param name="M">the mesh to be used.</param>
            public static void AddToCMControl(string Title, double[] Values, Mesh M)
            {
                UI.PachydermAc_PlugIn Pach = UI.PachydermAc_PlugIn.Instance;
                UI.Pach_MapCustom.Add_Result(Title, Values, M);
            }

            /// <summary>
            /// Clears the custom mapping control of all stored data.
            /// </summary>
            public static void ClearCMControl()
            {
                UI.PachydermAc_PlugIn Pach = UI.PachydermAc_PlugIn.Instance;
                UI.Pach_MapCustom.Clear();
            }

            /// <summary>
            /// Meters per model unit in the active document. Unitless documents retain the meter convention.
            /// </summary>
            public static double ModelToMetersScale => GetModelToMetersScale(Rhino.RhinoDoc.ActiveDoc);

            public static double GetModelToMetersScale(Rhino.RhinoDoc doc)
            {
                if (doc == null || doc.ModelUnitSystem == Rhino.UnitSystem.None) return 1;
                double scale;
                if (doc.ModelUnitSystem == Rhino.UnitSystem.CustomUnits)
                {
                    if (!doc.GetCustomUnitSystem(true, out string _, out scale)) throw new InvalidOperationException("Unable to read the document's custom unit scale.");
                }
                else scale = Rhino.RhinoMath.UnitScale(doc.ModelUnitSystem, Rhino.UnitSystem.Meters);
                if (scale <= 0 || double.IsNaN(scale) || double.IsInfinity(scale)) throw new InvalidOperationException("The document must have a valid model unit scale.");
                return scale;
            }

            public static double MetersToModelScale => 1.0 / ModelToMetersScale;

            public static double ModelToMeters(double value)
            {
                return value * ModelToMetersScale;
            }

            public static double MetersToModel(double value)
            {
                return value * MetersToModelScale;
            }

            /// <summary>
            /// Converts document coordinates to simulation meters. Capture the scale before background work.
            /// </summary>
            public static Hare.Geometry.Point ModelPointToHare(Point3d Point, Rhino.RhinoDoc doc = null)
            {
                double scale = GetModelToMetersScale(doc ?? Rhino.RhinoDoc.ActiveDoc);
                return new Hare.Geometry.Point(Point.X * scale, Point.Y * scale, Point.Z * scale);
            }

            /// <summary>
            /// Converts simulation meters to coordinates in the destination document.
            /// </summary>
            public static Point3d HarePointToModel(Hare.Geometry.Point Point, Rhino.RhinoDoc doc = null)
            {
                double scale = 1.0 / GetModelToMetersScale(doc ?? Rhino.RhinoDoc.ActiveDoc);
                return new Point3d(Point.x * scale, Point.y * scale, Point.z * scale);
            }

            /// <summary>
            /// Changes geometry type only; coordinates and units are preserved.
            /// </summary>
            public static Hare.Geometry.Point RPttoHPt(Point3d Point)
            {
                return new Hare.Geometry.Point(Point.X, Point.Y, Point.Z);
            }

            public static Hare.Geometry.Vector RPttoHPt(Vector3d Point)
            {
                return new Hare.Geometry.Vector(Point.X, Point.Y, Point.Z);
            }

            /// <summary>
            /// Changes geometry type only; coordinates and units are preserved.
            /// </summary>
            public static Point3d HPttoRPt(Hare.Geometry.Point Point)
            {
                return new Point3d(Point.x, Point.y, Point.z);
            }

            public static Vector3d HPttoRPt(Hare.Geometry.Vector Point)
            {
                return new Vector3d(Point.dx, Point.dy, Point.dz);
            }

            /// <summary>
            /// Displays custom mapping control.
            /// </summary>
            public static void Show_CM_Control()
            {
                Rhino.UI.Panels.OpenPanel(new System.Guid("1c48c00e-abd8-40fd-8642-2ce7daa90ed5"));
            }

            public static class Ray_Acoustics
            {
                /// <summary>
                /// Calculates the direction of a specular reflection.
                /// </summary>
                /// <param name="R"></param>
                /// <param name="u"></param>
                /// <param name="v"></param>
                /// <param name="Face_ID"></param>
                public static void SpecularReflection(ref Hare.Geometry.Vector R, ref Environment.Scene Room, ref double u, ref double v, ref int Face_ID)
                {
                    Hare.Geometry.Vector local_N = Room.Normal(Face_ID, u, v);
                    R -= local_N * Hare.Geometry.Hare_math.Dot(R, local_N) * 2;
                }
            }

            public static Mesh PlotMesh(PachMapReceiver[] Rec_List, Eto.Drawing.Color[] C)
            {
                Mesh MM = HaretoRhinoMesh(Rec_List[0].Map_Mesh, Rec_List[0].Rec_Vertex);

                if (!Rec_List[0].Rec_Vertex)
                {
                    Mesh MF = new Mesh();
                    MF.Vertices.UseDoublePrecisionVertices = true;
                    for (int i = 0; i < MM.Faces.Count; i++)
                    {
                        if (MM.Faces[i].IsQuad)
                        {
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].A));
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].B));
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].C));
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].D));
                            int f = MF.Vertices.Count - 4;
                            MF.Faces.AddFace(f, f + 1, f + 2, f + 3);
                            MF.VertexColors.SetColor(f, C[i].Rb, C[i].Gb, C[i].Bb);
                            MF.VertexColors.SetColor(f + 1, C[i].Rb, C[i].Gb, C[i].Bb);
                            MF.VertexColors.SetColor(f + 2, C[i].Rb, C[i].Gb, C[i].Bb);
                            MF.VertexColors.SetColor(f + 3, C[i].Rb, C[i].Gb, C[i].Bb);
                        }
                        else
                        {
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].A));
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].B));
                            MF.Vertices.Add(MM.Vertices.Point3dAt(MM.Faces[i].C));
                            int f = MF.Vertices.Count - 3;
                            MF.Faces.AddFace(f, f + 1, f + 2);
                            MF.VertexColors.SetColor(f, C[i].Rb, C[i].Gb, C[i].Bb);
                            MF.VertexColors.SetColor(f + 1, C[i].Rb, C[i].Gb, C[i].Bb);
                            MF.VertexColors.SetColor(f + 2, C[i].Rb, C[i].Gb, C[i].Bb);
                        }
                    }
                    MF.CollapseFacesByArea(0.01, 1000);
                    //MF.CollapseFacesByByAspectRatio(.1);
                    MF.Transform(Transform.Scale(Point3d.Origin, MetersToModelScale));
                    return MF;
                }
                else
                {
                    List<System.Drawing.Color> colors = new List<System.Drawing.Color>();
                    foreach (Eto.Drawing.Color c in C) colors.Add(System.Drawing.Color.FromArgb(c.Ab, c.Rb, c.Gb, c.Bb));
                    MM.VertexColors.SetColors(colors.ToArray());
                    MM.Transform(Transform.Scale(Point3d.Origin, MetersToModelScale));
                    return MM;
                }
            }

            public static Mesh PlotMeshTextured(PachMapReceiver[] Rec_List, Eto.Drawing.Color[] C, out string texturePath, int cellSize = 4,
                double textureSaturation = 1.20, // 1.0 = no change
                double textureValue = 1.05,      // 1.0 = no change (HSV V multiplier)
                double textureGamma = 1.00       // 1.0 = no change (RGB gamma)
            )
            {
                if (Rec_List == null || Rec_List.Length == 0)
                    throw new ArgumentException("Rec_List is null or empty.");

                if (Rec_List[0].Rec_Vertex)
                    throw new NotSupportedException(
                        "This combined mode is intended for per-face colors (Rec_Vertex == false).");

                using var source = HareMeshToModel(Rec_List[0].Map_Mesh, Rec_List[0].Rec_Vertex);

                int faceCount = source.Faces.Count;
                if (C == null || C.Length < faceCount)
                    throw new ArgumentException("Color array must contain at least one color per face.");

                // Build a square-ish atlas.
                int cols = (int)Math.Ceiling(Math.Sqrt(faceCount));
                int rows = (int)Math.Ceiling((double)faceCount / cols);

                int atlasWidth = Math.Max(1, cols * cellSize);
                int atlasHeight = Math.Max(1, rows * cellSize);

                // Save atlas to a temp PNG file that Rhino can reference
                texturePath = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(),
                    $"PachydermFalseColor_{Guid.NewGuid():N}.png");

                // Create atlas image (cross-platform via SkiaSharp).
                using (var bitmap = new SKBitmap(atlasWidth, atlasHeight, SKColorType.Rgba8888, SKAlphaType.Premul))
                using (var canvas = new SKCanvas(bitmap))
                {
                    canvas.Clear(SKColors.Transparent);

                    for (int i = 0; i < faceCount; i++)
                    {
                        int col = i % cols;
                        int row = i / cols;

                        int px = col * cellSize;
                        int py = row * cellSize;

                        // Boost ONLY the texture color
                        var boosted = BoostTextureColor(
                            (byte)C[i].Rb, (byte)C[i].Gb, (byte)C[i].Bb, (byte)C[i].Ab,
                            textureSaturation, textureValue, textureGamma);

                        using (var paint = new SKPaint { Color = boosted, IsAntialias = false })
                        {
                            canvas.DrawRect(px, py, cellSize, cellSize, paint);
                        }
                    }

                    using (var image = SKImage.FromBitmap(bitmap))
                    using (var data = image.Encode(SKEncodedImageFormat.Png, 100))
                    using (var stream = System.IO.File.OpenWrite(texturePath))
                    {
                        data.SaveTo(stream);
                    }
                }

                return BuildTexturedMapMesh(source, C, cols, rows, cellSize, false);
            }

            private static Mesh BuildTexturedMapMesh(Mesh source, Eto.Drawing.Color[] faceColors, int cols, int rows, int cellSize, bool splitQuads)
            {
                var mapped = new Mesh();
                mapped.Vertices.UseDoublePrecisionVertices = true;
                var vertexColors = faceColors == null ? null : new List<Color>(source.Faces.Count * 4);
                int padding = splitQuads ? 1 : 0;

                for (int i = 0; i < source.Faces.Count; i++)
                {
                    MeshFace face = source.Faces[i];
                    int col = i % cols;
                    int row = i / cols;
                    float u0 = (col * cellSize + padding + 0.5f) / (cols * cellSize);
                    float u1 = ((col + 1) * cellSize - padding - 0.5f) / (cols * cellSize);
                    float v0 = 1 - (row * cellSize + padding + 0.5f) / (rows * cellSize);
                    float v1 = 1 - ((row + 1) * cellSize - padding - 0.5f) / (rows * cellSize);
                    int first = mapped.Vertices.Count;

                    mapped.Vertices.Add(source.Vertices.Point3dAt(face.A));
                    mapped.Vertices.Add(source.Vertices.Point3dAt(face.B));
                    mapped.Vertices.Add(source.Vertices.Point3dAt(face.C));
                    mapped.TextureCoordinates.Add(u0, v1);
                    mapped.TextureCoordinates.Add(u1, v1);
                    mapped.TextureCoordinates.Add(face.IsQuad ? u1 : (u0 + u1) * 0.5f, v0);
                    if (face.IsQuad)
                    {
                        mapped.Vertices.Add(source.Vertices.Point3dAt(face.D));
                        mapped.TextureCoordinates.Add(u0, v0);
                    }

                    // The rasterizer uses A-C for quads, so use that diagonal on the burned mesh too.
                    if (face.IsQuad && !splitQuads) mapped.Faces.AddFace(first, first + 1, first + 2, first + 3);
                    else
                    {
                        mapped.Faces.AddFace(first, first + 1, first + 2);
                        if (face.IsQuad) mapped.Faces.AddFace(first, first + 2, first + 3);
                    }

                    if (vertexColors != null)
                    {
                        var color = Color.FromArgb(faceColors[i].Ab, faceColors[i].Rb, faceColors[i].Gb, faceColors[i].Bb);
                        for (int j = first; j < mapped.Vertices.Count; j++) vertexColors.Add(color);
                    }
                }

                if (vertexColors != null) mapped.VertexColors.SetColors(vertexColors.ToArray());
                mapped.Normals.ComputeNormals();
                mapped.Compact();
                return mapped;
            }

            internal static BurnedMapProjection PlotMeshTextured(PachMapReceiver result, IReadOnlyList<RhinoObject> imageObjects,
                BurnedMapProjection previous)
            {
                var doc = imageObjects[0].Document;
                double modelToMeters = GetModelToMetersScale(doc);
                var imageSources = imageObjects.Select(MapImageSource.FromObject).ToArray();
                if (previous != null && previous.Matches(result, doc.RuntimeSerialNumber, modelToMeters, doc.ModelAbsoluteTolerance, imageSources))
                    return previous;

                var images = new List<MapImage>(imageObjects.Count);
                var sourcesUsed = new List<Guid>(imageObjects.Count);
                try
                {
                    for (int i = 0; i < imageObjects.Count; i++)
                    {
                        var image = MapImage.FromObject(imageObjects[i], imageSources[i].Filename);
                        if (image == null) continue;
                        images.Add(image);
                        sourcesUsed.Add(imageObjects[i].Id);
                    }
                    if (images.Count == 0)
                        throw new InvalidOperationException("Select meshes with readable bitmap textures and usable texture coordinates.");
                    if (images.Count < imageObjects.Count)
                        Rhino.RhinoApp.WriteLine($"Plot Burned Map: {imageObjects.Count - images.Count} selected meshes have no usable image texture.");

                    return PlotMeshTextured(result, doc, modelToMeters, imageSources, sourcesUsed.ToArray(), images);
                }
                finally
                {
                    foreach (var image in images) image.Dispose();
                }
            }

            private static BurnedMapProjection PlotMeshTextured(PachMapReceiver result, Rhino.RhinoDoc doc, double modelToMeters,
                MapImageSource[] imageSources, Guid[] sourcesUsed, List<MapImage> images)
            {
                using var source = HareMeshToModel(result.Map_Mesh, true);
                int faceCount = source.Faces.Count;
                if (faceCount == 0) throw new InvalidOperationException("The acoustic result mesh is empty.");

                var sampleVertices = new Point3d[source.Vertices.Count];
                bool offset = result.Mesh_Offset && !result.Z_Displacement;
                double increment = result.increment / modelToMeters;
                for (int i = 0; i < sampleVertices.Length; i++)
                {
                    sampleVertices[i] = source.Vertices.Point3dAt(i);
                    if (!offset) continue;
                    var normal = result.Map_Mesh.Vertex_Normals[i];
                    sampleVertices[i] -= new Vector3d(normal.dx, normal.dy, normal.dz) * increment;
                }

                int cols = (int)Math.Ceiling(Math.Sqrt(faceCount));
                int rows = (faceCount + cols - 1) / cols;
                int cellSize = Math.Clamp(2048 / cols, 4, 64);
                int width = cols * cellSize;
                int height = rows * cellSize;
                using var imageBounds = new RTree();
                for (int i = 0; i < images.Count; i++)
                    imageBounds.Insert(images[i].Geometry.GetBoundingBox(true), i);
                var candidates = new List<int>();
                EventHandler<RTreeEventArgs> addCandidate = (sender, args) => candidates.Add(args.Id);
                var projectedPixels = new SKColor[checked(width * height)];
                bool[] untextured = null;
                double searchDistance = Math.Max(doc.ModelAbsoluteTolerance * 2, increment * 0.5);
                double interior = cellSize - 3; // Pixel centers, including a one-pixel gutter at each end.
                bool overlap = false;
                bool touching = false;
                double toleranceSquared = doc.ModelAbsoluteTolerance * doc.ModelAbsoluteTolerance;


                for (int i = 0; i < faceCount; i++)
                {
                    MeshFace face = source.Faces[i];
                    var a = sampleVertices[face.A];
                    var ab = sampleVertices[face.B] - a;
                    var ac = sampleVertices[face.C] - a;
                    var ad = sampleVertices[face.D] - a;

                    // Saved maps have geometry but may lack the original receiver spacing and display offset.
                    double faceSearchDistance = increment > 0 ? searchDistance :
                        Math.Max(searchDistance, 1.5 * Math.Sqrt(Math.Max(ab.SquareLength, Math.Max(ac.SquareLength, ad.SquareLength))));
                    var bounds = new BoundingBox(a, a);
                    bounds.Union(sampleVertices[face.B]);
                    bounds.Union(sampleVertices[face.C]);
                    if (face.IsQuad) bounds.Union(sampleVertices[face.D]);
                    bounds.Inflate(faceSearchDistance);
                    candidates.Clear();
                    imageBounds.Search(bounds, addCandidate);
                    candidates.Sort();

                    int start = i / cols * cellSize * width + i % cols * cellSize;

                    for (int y = 0; y < cellSize; y++)
                    {
                        double t = 1 - Math.Clamp((y - 1) / interior, 0, 1);
                        for (int x = 0; x < cellSize; x++)
                        {
                            double u = Math.Clamp((x - 1) / interior, 0, 1);
                            MapTexelWeights(u, t, face.IsQuad, out double wb, out double wc, out double wd);
                            int pixel = start + y * width + x;
                            var position = a + ab * wb + ac * wc + ad * wd;
                            if (TrySampleMapImages(position, faceSearchDistance, images, candidates, out var imageColor, out double distanceSquared))
                            {
                                projectedPixels[pixel] = imageColor;
                                overlap = true;
                                if (!offset && !touching) touching = distanceSquared <= toleranceSquared;
                            }
                            else
                            {
                                untextured ??= new bool[projectedPixels.Length];
                                untextured[pixel] = true;
                            }
                        }
                    }
                }
                if (!overlap) throw new InvalidOperationException("None of the textured meshes overlap the acoustic map.");

                // Prevent the burned copy from fighting the source texture when both surfaces coincide.
                if (touching)
                {
                    double lift = Math.Max(doc.ModelAbsoluteTolerance, increment * 0.001);
                    for (int i = 0; i < source.Vertices.Count; i++)
                    {
                        var normal = source.Normals[i];
                        var point = source.Vertices.Point3dAt(i) + new Vector3d(normal.X, normal.Y, normal.Z) * lift;
                        source.Vertices.SetVertex(i, point);
                    }
                }

                var mapped = BuildTexturedMapMesh(source, null, cols, rows, cellSize, true);
                try
                {
                    return new BurnedMapProjection(result, doc.RuntimeSerialNumber, modelToMeters, doc.ModelAbsoluteTolerance,
                        imageSources, sourcesUsed, mapped, source.Faces.ToArray(), source.Vertices.Count, cols, cellSize,
                        width, height, projectedPixels, untextured);
                }
                catch
                {
                    mapped.Dispose();
                    throw;
                }
            }

            internal sealed class BurnedMapProjection : IDisposable
            {
                public Mesh Mesh { get; }
                public SKBitmap ImageAtlas { get; }
                public Guid[] SourcesUsed { get; }
                private readonly PachMapReceiver result;
                private readonly uint document;
                private readonly double modelToMeters;
                private readonly double modelTolerance;
                private readonly MapImageSource[] imageSources;
                private readonly MeshFace[] faces;
                private readonly int sampleCount;
                private readonly int columns;
                private readonly int cellSize;
                private readonly SKColor[] projectedPixels;
                private readonly bool[] untextured;

                public BurnedMapProjection(PachMapReceiver result, uint document, double modelToMeters, double modelTolerance,
                    MapImageSource[] imageSources, Guid[] sourcesUsed, Mesh mesh, MeshFace[] faces, int vertexCount, int columns, int cellSize,
                    int width, int height, SKColor[] projectedPixels, bool[] untextured)
                {
                    this.result = result;
                    this.document = document;
                    this.modelToMeters = modelToMeters;
                    this.modelTolerance = modelTolerance;
                    this.imageSources = imageSources;
                    SourcesUsed = sourcesUsed;
                    Mesh = mesh;
                    this.faces = faces;
                    sampleCount = result.Rec_Vertex ? vertexCount : faces.Length;
                    this.columns = columns;
                    this.cellSize = cellSize;
                    this.projectedPixels = untextured == null ? null : projectedPixels;
                    this.untextured = untextured;
                    ImageAtlas = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul) { Pixels = projectedPixels };
                }

                public bool Matches(PachMapReceiver map, uint document, double scale, double tolerance, MapImageSource[] sources)
                {
                    return ReferenceEquals(result, map) && this.document == document && scale == modelToMeters &&
                        tolerance == modelTolerance && imageSources.SequenceEqual(sources);
                }

                public SKBitmap ColorAtlas(Eto.Drawing.Color[] colors)
                {
                    if (colors.Length != sampleCount)
                        throw new InvalidOperationException("The acoustic colors do not match the result mesh.");

                    int width = ImageAtlas.Width;
                    var pixels = new SKColor[checked(width * ImageAtlas.Height)];
                    double interior = cellSize - 3;
                    for (int i = 0; i < faces.Length; i++)
                    {
                        int start = i / columns * cellSize * width + i % columns * cellSize;
                        if (!result.Rec_Vertex)
                        {
                            var flat = colors[i];
                            var color = new SKColor((byte)flat.Rb, (byte)flat.Gb, (byte)flat.Bb, (byte)flat.Ab);
                            for (int y = 0; y < cellSize; y++) pixels.AsSpan(start + y * width, cellSize).Fill(color);
                            continue;
                        }

                        MeshFace face = faces[i];
                        var ca = colors[face.A];
                        var cb = colors[face.B];
                        var cc = colors[face.C];
                        var cd = colors[face.D];
                        for (int y = 0; y < cellSize; y++)
                        {
                            double t = 1 - Math.Clamp((y - 1) / interior, 0, 1);
                            for (int x = 0; x < cellSize; x++)
                            {
                                double u = Math.Clamp((x - 1) / interior, 0, 1);
                                MapTexelWeights(u, t, face.IsQuad, out double wb, out double wc, out double wd);
                                double wa = 1 - wb - wc - wd;
                                pixels[start + y * width + x] = new SKColor(
                                    (byte)Math.Round(wa * ca.Rb + wb * cb.Rb + wc * cc.Rb + wd * cd.Rb),
                                    (byte)Math.Round(wa * ca.Gb + wb * cb.Gb + wc * cc.Gb + wd * cd.Gb),
                                    (byte)Math.Round(wa * ca.Bb + wb * cb.Bb + wc * cc.Bb + wd * cd.Bb),
                                    (byte)Math.Round(wa * ca.Ab + wb * cb.Ab + wc * cc.Ab + wd * cd.Ab));
                            }
                        }
                    }

                    if (untextured != null)
                    {
                        // Outside the imagery, retain the acoustic color at every opacity.
                        for (int i = 0; i < pixels.Length; i++)
                            if (untextured[i]) projectedPixels[i] = pixels[i];
                        ImageAtlas.Pixels = projectedPixels;
                    }
                    return new SKBitmap(ImageAtlas.Info) { Pixels = pixels };
                }

                public void Dispose()
                {
                    ImageAtlas.Dispose();
                    Mesh.Dispose();
                }
            }

            internal readonly record struct MapImageSource(Guid Id, uint ObjectSerial, uint GeometryCrc, string Filename, long FileLength,
                DateTime LastWriteUtc, int Channel, uint MappingCrc, Transform MappingTransform, TextureProjectionModes Projection,
                TextureUvwWrapping WrapU, TextureUvwWrapping WrapV, Transform UvwTransform)
            {
                public static MapImageSource FromObject(RhinoObject obj)
                {
                    using var material = obj.GetMaterial(true);
                    using var texture = material?.GetBitmapTexture();
                    var source = new MapImageSource(obj.Id, obj.RuntimeSerialNumber, obj.Geometry.DataCRC(0), null, 0, default, 0, 0,
                        Transform.Identity, default, default, default, Transform.Identity);
                    if (texture == null || !texture.Enabled || string.IsNullOrWhiteSpace(texture.FileName)) return source;

                    var doc = obj.Document;
                    string filename = doc.FindFile(texture.FileName);
                    if (!File.Exists(filename)) doc.Bitmaps.Find(texture.FileName, true, out filename);
                    if (!File.Exists(filename)) return source;

                    var file = new FileInfo(filename);
                    using var mapping = obj.GetTextureMapping(texture.MappingChannelId, out Transform mappingTransform);
                    return source with
                    {
                        Filename = file.FullName,
                        FileLength = file.Length,
                        LastWriteUtc = file.LastWriteTimeUtc,
                        Channel = texture.MappingChannelId,
                        MappingCrc = mapping?.DataCRC(0) ?? 0,
                        MappingTransform = mapping == null ? Transform.Identity : mappingTransform,
                        Projection = texture.ProjectionMode,
                        WrapU = texture.WrapU,
                        WrapV = texture.WrapV,
                        UvwTransform = texture.ApplyUvwTransform ? texture.UvwTransform : Transform.Identity
                    };
                }
            }

            private static bool TrySampleMapImages(Point3d position, double searchDistance, List<MapImage> images,
                List<int> candidates, out SKColor color, out double distanceSquared)
            {
                MapImage nearest = null;
                MeshPoint nearestPoint = null;
                distanceSquared = double.PositiveInfinity;
                foreach (int index in candidates)
                {
                    var image = images[index];
                    var sample = image.Geometry.ClosestMeshPoint(position, searchDistance);
                    if (sample == null) continue;
                    double distance = sample.Point.DistanceToSquared(position);
                    if (distance >= distanceSquared) continue;
                    nearest = image;
                    nearestPoint = sample;
                    distanceSquared = distance;
                    if (distance == 0) break;
                }

                color = nearest == null ? default : nearest.Sample(nearestPoint);
                return nearest != null;
            }

            private sealed class MapImage : IDisposable
            {
                public Mesh Geometry { get; }
                private readonly Point3d[] coordinates;
                private readonly SKColor[] pixels;
                private readonly int width;
                private readonly int height;
                private readonly bool repeatU;
                private readonly bool repeatV;

                private MapImage(Mesh geometry, Point3d[] coordinates, SKBitmap bitmap, Texture texture)
                {
                    Geometry = geometry;
                    this.coordinates = coordinates;
                    pixels = bitmap.Pixels;
                    width = bitmap.Width;
                    height = bitmap.Height;
                    repeatU = texture.WrapU == TextureUvwWrapping.Repeat;
                    repeatV = texture.WrapV == TextureUvwWrapping.Repeat;
                }

                public static MapImage FromObject(RhinoObject obj, string filename)
                {
                    if (filename == null || obj.Geometry is not Mesh mesh || mesh.Faces.Count == 0) return null;
                    using var material = obj.GetMaterial(true);
                    using var texture = material?.GetBitmapTexture();
                    if (texture == null) return null;

                    using var bitmap = SKBitmap.Decode(filename);
                    if (bitmap == null) return null;

                    var geometry = mesh.DuplicateMesh();
                    try
                    {
                        geometry.SetCachedTextureCoordinatesFromMaterial(obj, material);
                        var cached = geometry.GetCachedTextureCoordinates(obj, texture);
                        var uv = new Point3d[geometry.Vertices.Count];
                        if (cached != null && cached.Count == uv.Length) cached.CopyTo(uv, 0);
                        else if (geometry.TextureCoordinates.Count == uv.Length)
                        {
                            for (int i = 0; i < uv.Length; i++)
                            {
                                var point = geometry.TextureCoordinates[i];
                                uv[i] = new Point3d(point.X, point.Y, 0);
                            }
                        }
                        else return null;

                        if (texture.ApplyUvwTransform)
                        {
                            var transform = texture.UvwTransform;
                            for (int i = 0; i < uv.Length; i++) uv[i].Transform(transform);
                        }

                        var image = new MapImage(geometry, uv, bitmap, texture);
                        geometry = null;
                        return image;
                    }
                    finally { geometry?.Dispose(); }
                }

                public SKColor Sample(MeshPoint sample)
                {
                    MeshFace face = Geometry.Faces[sample.FaceIndex];
                    var weights = sample.T;
                    double u = weights[0] * coordinates[face.A].X + weights[1] * coordinates[face.B].X +
                        weights[2] * coordinates[face.C].X + weights[3] * coordinates[face.D].X;
                    double v = weights[0] * coordinates[face.A].Y + weights[1] * coordinates[face.B].Y +
                        weights[2] * coordinates[face.C].Y + weights[3] * coordinates[face.D].Y;
                    int x = ImageCoordinate(u, repeatU, width);
                    int y = height - 1 - ImageCoordinate(v, repeatV, height);
                    return pixels[y * width + x];
                }

                private static int ImageCoordinate(double value, bool repeat, int length)
                {
                    value = repeat ? value - Math.Floor(value) : Math.Clamp(value, 0, 1);
                    return Math.Min(length - 1, (int)(value * length));
                }

                public void Dispose()
                {
                    Geometry.Dispose();
                }
            }

            private static void MapTexelWeights(double u, double t, bool quad, out double wb, out double wc, out double wd)
            {
                if (quad)
                {
                    wb = Math.Max(0, u - t);
                    wc = Math.Min(u, t);
                    wd = Math.Max(0, t - u);
                }
                else
                {
                    // Extend the nearest edge texel into the unused parts of the cell.
                    wb = Math.Clamp(u - 0.5 * t, 0, 1 - t);
                    wc = t;
                    wd = 0;
                }
            }

            internal static void WriteMapTexture(SKBitmap imageAtlas, SKBitmap colorAtlas, int opacity, string filename)
            {
                using var bitmap = new SKBitmap(imageAtlas.Info);
                using (var canvas = new SKCanvas(bitmap))
                using (var tint = new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(255 * opacity / 100.0)) })
                {
                    canvas.Clear(SKColors.Transparent);
                    canvas.DrawBitmap(imageAtlas, 0, 0);
                    canvas.DrawBitmap(colorAtlas, 0, 0, tint);
                }
                using var pixels = bitmap.PeekPixels();
                using var stream = File.Create(filename);
                if (!pixels.Encode(stream, new SKPngEncoderOptions(SKPngEncoderFilterFlags.NoFilters, 1)))
                    throw new IOException("The map texture could not be written.");
            }

            internal static void AddBurnedMap(Rhino.RhinoDoc doc, Mesh mesh, SKBitmap imageAtlas, SKBitmap colorAtlas, int opacity)
            {
                string folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "Pachyderm", "Map Textures");
                Directory.CreateDirectory(folder);
                string filename = Path.Combine(folder, $"PachydermMap_{Guid.NewGuid():N}.png");
                int bitmap = -1;
                int materialIndex = -1;
                uint undo = doc.BeginUndoRecord("Plot Burned Map");
                try
                {
                    WriteMapTexture(imageAtlas, colorAtlas, opacity, filename);
                    bitmap = doc.Bitmaps.AddBitmap(filename, false);
                    if (bitmap < 0) throw new InvalidOperationException("Rhino could not store the map texture in the document.");

                    using var material = new Rhino.DocObjects.Material { Name = "Pachyderm Burned Map", DiffuseColor = Color.White };
                    if (!material.SetBitmapTexture(filename)) throw new InvalidOperationException("Rhino could not create the map material.");
                    materialIndex = doc.Materials.Add(material);
                    if (materialIndex < 0) throw new InvalidOperationException("Rhino could not store the map material.");

                    using var attributes = new ObjectAttributes
                    {
                        Name = "Pachyderm Burned Map",
                        MaterialSource = ObjectMaterialSource.MaterialFromObject,
                        MaterialIndex = materialIndex,
                        WireDensity = -1
                    };
                    var displayMode = Rhino.Display.DisplayModeDescription.GetDisplayMode(Rhino.Display.DisplayModeDescription.RenderedId);
                    if (displayMode != null) attributes.SetDisplayModeOverride(displayMode);
                    if (doc.Objects.AddMesh(mesh, attributes) == Guid.Empty)
                        throw new InvalidOperationException("Rhino could not add the burned map to the document.");
                }
                catch
                {
                    if (materialIndex >= 0) doc.Materials.DeleteAt(materialIndex);
                    if (bitmap >= 0) doc.Bitmaps.DeleteBitmap(filename);
                    if (File.Exists(filename)) File.Delete(filename);
                    throw;
                }
                finally
                {
                    if (undo != 0) doc.EndUndoRecord(undo);
                }
            }


            /// <summary>
            /// Boosts the texture color: optional HSV saturation/value boost + optional gamma lift.
            /// Leaves alpha unchanged.
            /// </summary>
            private static SKColor BoostTextureColor(
                byte r, byte g, byte b, byte a,
                double satMul, double valMul, double gamma)
            {
                // 1) HSV boost (saturation/value)
                RgbToHsv(r / 255.0, g / 255.0, b / 255.0, out double h, out double s, out double v);
                s = Clamp01(s * satMul);
                v = Clamp01(v * valMul);

                HsvToRgb(h, s, v, out double rr, out double gg, out double bb);

                // 2) Optional gamma lift (apply to RGB after HSV)
                if (Math.Abs(gamma - 1.0) > 1e-6)
                {
                    // gamma < 1 brightens mids; gamma > 1 darkens mids
                    rr = Clamp01(Math.Pow(rr, gamma));
                    gg = Clamp01(Math.Pow(gg, gamma));
                    bb = Clamp01(Math.Pow(bb, gamma));
                }

                return new SKColor(
                    (byte)Math.Round(Clamp01(rr) * 255.0),
                    (byte)Math.Round(Clamp01(gg) * 255.0),
                    (byte)Math.Round(Clamp01(bb) * 255.0),
                    a);
            }

            private static void RgbToHsv(double r, double g, double b, out double h, out double s, out double v)
            {
                double max = Math.Max(r, Math.Max(g, b));
                double min = Math.Min(r, Math.Min(g, b));
                double d = max - min;

                v = max;
                s = max <= 1e-12 ? 0.0 : d / max;

                if (d <= 1e-12)
                {
                    h = 0.0;
                    return;
                }

                if (max == r) h = 60.0 * (((g - b) / d) % 6.0);
                else if (max == g) h = 60.0 * (((b - r) / d) + 2.0);
                else h = 60.0 * (((r - g) / d) + 4.0);

                if (h < 0.0) h += 360.0;
            }

            private static void HsvToRgb(double h, double s, double v, out double r, out double g, out double b)
            {
                double c = v * s;
                double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
                double m = v - c;

                double rr, gg, bb;
                if (h < 60.0) { rr = c; gg = x; bb = 0; }
                else if (h < 120.0) { rr = x; gg = c; bb = 0; }
                else if (h < 180.0) { rr = 0; gg = c; bb = x; }
                else if (h < 240.0) { rr = 0; gg = x; bb = c; }
                else if (h < 300.0) { rr = x; gg = 0; bb = c; }
                else { rr = c; gg = 0; bb = x; }

                r = rr + m;
                g = gg + m;
                b = bb + m;
            }

            private static double Clamp01(double x) => x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x);

            public static void PlotMapValues(PachMapReceiver[] RecList, double[] Values, int decimals = 0)
            {
                if (RecList == null) throw new ArgumentNullException();
                int step = (int)Math.Ceiling((double)RecList[0].Rec_List.Length / 100);
                for (int i = 0; i < RecList[0].Rec_List.Length; i += step)
                {
                    Plane P = Plane.WorldXY;
                    P.Origin = HarePointToModel(RecList[0].Rec_List[i].Origin);
                    string t = (Math.Round(Values[i], decimals)).ToString();
                    Rhino.RhinoDoc.ActiveDoc.Objects.AddText(t, P, RecList[0].Rec_List[0].Radius, "Arial", true, false);
                }
            }
            public static Hare.Geometry.Point SourcePoint(RhinoObject source)
            {
                if (source == null || source.Geometry == null) return Utilities.RCPachTools.RPttoHPt(Point3d.Unset);

                if (source.Geometry is Rhino.Geometry.Point pt)
                {
                    return Utilities.RCPachTools.ModelPointToHare(pt.Location, source.Document);
                }

                return Utilities.RCPachTools.ModelPointToHare(source.Geometry.GetBoundingBox(true).Center, source.Document);
            }

            public static Vector3d SourceAimDirection(RhinoObject source)
            {
                if (source == null || source.Geometry == null) return Vector3d.YAxis;

                double alt = 0;
                double azi = 0;

                string aiming = source.Geometry.GetUserString("Aiming");

                if (!string.IsNullOrWhiteSpace(aiming))
                {
                    string[] A = aiming.Split(';');

                    if (A.Length > 0)
                    {
                        if (!double.TryParse(A[0], NumberStyles.Float, CultureInfo.InvariantCulture, out alt))
                            double.TryParse(A[0], out alt);
                    }

                    if (A.Length > 1)
                    {
                        if (!double.TryParse(A[1], NumberStyles.Float, CultureInfo.InvariantCulture, out azi))
                            double.TryParse(A[1], out azi);
                    }
                }

                double a = alt * Math.PI / 180.0;
                double z = azi * Math.PI / 180.0;

                // Local forward direction is +Y. Axial rotation is about Y,
                // so it does not affect the loudspeaker's forward axis.
                Vector3d direction = new Vector3d(
                    -Math.Sin(z) * Math.Cos(a),
                     Math.Cos(z) * Math.Cos(a),
                     Math.Sin(a));

                if (!direction.Unitize()) direction = Vector3d.YAxis;

                return direction;
            }

            public static Hare.Geometry.Vector[] SourceAimingVector(Rhino.DocObjects.RhinoObject[] obj)
            {
                Hare.Geometry.Vector[] dirs = new Hare.Geometry.Vector[obj.Length];
                
                for(int i = 0; i < obj.Length; i++)
                {
                    dirs[i] = SourceAimingVector(obj[i]);
                }

                return dirs;
            }

            public static Hare.Geometry.Vector SourceAimingVector(Rhino.DocObjects.RhinoObject source)
            {
                double alt = 0;
                double azi = 0;

                if (source != null && source.Geometry != null)
                {
                    string aiming = source.Geometry.GetUserString("Aiming");

                    if (!string.IsNullOrWhiteSpace(aiming))
                    {
                        string[] A = aiming.Split(';');

                        if (A.Length > 0)
                        {
                            if (!double.TryParse(A[0], System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out alt))
                            {
                                double.TryParse(A[0], out alt);
                            }
                        }

                        if (A.Length > 1)
                        {
                            if (!double.TryParse(A[1], System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out azi))
                            {
                                double.TryParse(A[1], out azi);
                            }
                        }
                    }
                }

                alt *= Math.PI / 180.0;
                azi *= Math.PI / 180.0;

                Hare.Geometry.Vector direction = new Hare.Geometry.Vector(
                    -Math.Sin(azi) * Math.Cos(alt),
                     Math.Cos(azi) * Math.Cos(alt),
                     Math.Sin(alt));

                direction.Normalize();

                return direction;
            }
        }
    }
}
