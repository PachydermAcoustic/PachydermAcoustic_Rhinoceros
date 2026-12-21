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
using Pachyderm_Acoustic.Environment;
using Rhino;
using Rhino.Commands;
using Rhino.Display;
using Rhino.DocObjects;
using Rhino.Geometry;
using Rhino.Input;
using Rhino.Input.Custom;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using static Pachyderm_Acoustic.Utilities.StandardConstructions;

namespace Pachyderm_Acoustic
{
    namespace UI
    {
        ///<summary> 
        /// A Rhino.NET plug-in can contain as many MRhinoCommand derived classes as it wants. 
        /// DO NOT create an instance of this class (this is the responsibility of Rhino.NET.) 
        ///</summary>
        [System.Runtime.InteropServices.Guid("9834c9e9-5f74-4dd2-9631-9cf23d0d9832")]
        public class Pach_Source_Object : Command
        {
            ///<summary> 
            /// Rhino tracks commands by their unique ID. Every command must have a unique id. 
            /// The Guid created by the project wizard is unique. You can create more Guids using 
            /// the "Create Guid" tool in the Tools menu. 
            ///</summary> 
            ///<returns>The id for this command</returns> 
            public Pach_Source_Object()
            {
                // Rhino only creates one instance of each command class defined in a
                // plug-in, so it is safe to store a refence in a static property.
                Instance = this;
            }

            ///<summary>The only instance of this command.</summary>
            public static Pach_Source_Object Instance
            {
                get;
                private set;
            }

            ///<returns>The command name as it appears on the Rhino command line</returns> 
            public override string EnglishName
            {
                get
                {
                    return "Insert_Source";
                }
            }

            ///<summary> This gets called when when the user runs this command.</summary> 
            protected override Result RunCommand(RhinoDoc doc, Rhino.Commands.RunMode mode)
            {
                SourceConduit m_source_conduit = SourceConduit.Instance;

                Rhino.Geometry.Point3d location;
                if (Rhino.Input.RhinoGet.GetPoint("Select Source Position", false, out location) != Result.Success) return Result.Cancel;

                Rhino.DocObjects.RhinoObject rhObj = doc.Objects.Find(doc.Objects.AddPoint(location));
                rhObj.Attributes.Name = "Acoustical Source";
                rhObj.Geometry.SetUserString("SourceType", "0");
                rhObj.Geometry.SetUserString("SWL", Utilities.PachTools.EncodeSourcePower(new double[] { 120, 120, 120, 120, 120, 120, 120, 120 }));
                rhObj.Geometry.SetUserString("Phase", "0;0;0;0;0;0;0;0");
                doc.Objects.ModifyAttributes(rhObj, rhObj.Attributes, true);

                m_source_conduit.SetSource(rhObj);
                doc.Views.Redraw();

                return Result.Success;
            }
        }

        [System.Runtime.InteropServices.Guid("B7AF8F7E-3A4A-4D13-A3E6-759084F5F8F1")]
        public class PachClusterSourceCommand : Command
        {
            ///<returns>The command name as it appears on the Rhino command line</returns> 
            public override string EnglishName
            {
                get
                {
                    return "Pach_Cluster_Source";
                }
            }

            ///<summary> This gets called when when the user runs this command.</summary> 
            protected override Result RunCommand(Rhino.RhinoDoc doc, RunMode mode)
            {
                Rhino.Input.RhinoGet.GetMultipleObjects("Select source objects to cluster...", false, Rhino.DocObjects.ObjectType.Point, out Rhino.DocObjects.ObjRef[] objRefs);

                List<Guid> SourceObjects = new List<Guid>();
                Guid clusterid = Guid.NewGuid();

                for (int i = 0; i < objRefs.Length; i++)
                {
                    if(objRefs[i].Object().Name == "Acoustical Source")
                    {
                        objRefs[i].Object().Geometry.SetUserString("Cluster", clusterid.ToString());
                        SourceObjects.Add(objRefs[i].ObjectId);
                    }
                }

                if (SourceObjects.Count == 0)
                {
                    Rhino.RhinoApp.WriteLine("No acoustical sources selected.");
                    return Result.Cancel;
                }

                Rhino.RhinoDoc.ActiveDoc.Groups.Add(SourceObjects);

                return Result.Success;
            }
        }

        [System.Runtime.InteropServices.Guid("2AE5A2A3-91EF-4D87-B2FC-5FB21FA2DE04")]
        public class Pach_SurfaceSource_Object : Command
        {
            ///<summary> 
            /// Rhino tracks commands by their unique ID. Every command must have a unique id. 
            /// The Guid created by the project wizard is unique. You can create more Guids using 
            /// the "Create Guid" tool in the Tools menu. 
            ///</summary> 
            ///<returns>The id for this command</returns> 
            public Pach_SurfaceSource_Object()
            {
                // Rhino only creates one instance of each command class defined in a
                // plug-in, so it is safe to store a refence in a static property.
                Instance = this;
            }

            ///<summary>The only instance of this command.</summary>
            public static Pach_SurfaceSource_Object Instance
            {
                get;
                private set;
            }

            ///<returns>The command name as it appears on the Rhino command line</returns> 
            public override string EnglishName
            {
                get
                {
                    return "Insert_SurfaceSource";
                }
            }

            //Sound Pressure Level at 1 m. of several kinds of people.
            //Average Speech Levels and Spectra in Various Speaking/Listening Conditions: A Summary of the Pearson, Bennett, & Fidell (1977) Report
            //Wayne O. Olsen, Mayo Clinic, Rochester, MN
            public double[][] Females = new double[][] { new double[] { 20, 36, 48, 49, 42, 39, 35, 35 }, new double[] { 20, 37, 51, 53, 49, 44, 42, 37 }, new double[] { 20, 35, 56, 59, 57, 53, 48, 43 }, new double[] { 20, 34, 58, 64, 66, 63, 56, 51 }, new double[] { 20, 30, 56, 69, 76, 75, 69, 58 } };
            public double[][] Males = new double[][] { new double[] { 20, 45, 49, 50, 42, 41, 38, 35 }, new double[] { 20, 51, 56, 57, 50, 47, 43, 36 }, new double[] { 20, 53, 59, 64, 58, 54, 49, 43 }, new double[] { 20, 56, 64, 72, 70, 66, 60, 50 }, new double[] { 20, 45, 70, 80, 84, 80, 72, 63 } };
            public double[][] Children = new double[][] { new double[] { 20, 27, 48, 52, 44, 41, 38, 38 }, new double[] { 20, 30, 53, 56, 50, 45, 43, 42 }, new double[] { 20, 31, 56, 60, 60, 55, 51, 46 }, new double[] { 20, 30, 56, 63, 66, 65, 57, 51 }, new double[] { 20, 45, 55, 69, 75, 72, 70, 58 } };

            ///<summary> This gets called when when the user runs this command.</summary> 
            protected override Result RunCommand(RhinoDoc doc, Rhino.Commands.RunMode mode)
            {
                SourceConduit m_source_conduit = SourceConduit.Instance;

                //Rhino.DocObjects.ObjRef location;

                string type = "custom";

                Rhino.Input.Custom.GetObject GO = new Rhino.Input.Custom.GetObject();
                GO.SetCommandPrompt("Select source surface...");
                GO.GeometryFilter = Rhino.DocObjects.ObjectType.Brep;
                GO.AddOption("Crowd");
                GO.GroupSelect = false;
                GO.SubObjectSelect = false;
                GO.EnableClearObjectsOnEntry(false);
                GO.EnableUnselectObjectsOnExit(false);
                GO.DeselectAllBeforePostSelect = false;

                int Men = 100, Women = 100, Kids = 100, effort = 0;

                do
                {
                    Rhino.Input.GetResult GR = GO.Get();

                    if (GR == Rhino.Input.GetResult.Option)
                    {
                        type = GO.Option().EnglishName;
                        if (type == "Crowd")
                        {
                            Rhino.Input.RhinoGet.GetInteger("Number of Men in Crowd...", true, ref Men);
                            Rhino.Input.RhinoGet.GetInteger("Number of Women in Crowd...", true, ref Women);
                            Rhino.Input.RhinoGet.GetInteger("Number of Children in Crowd...", true, ref Kids);

                            Rhino.Input.Custom.GetOption GOpt = new Rhino.Input.Custom.GetOption();
                            GOpt.SetCommandPrompt("Speech Activity");
                            GOpt.AddOption("SoftOrWhispered");
                            GOpt.AddOption("Conversation");
                            GOpt.AddOption("CompetingConversation");
                            GOpt.AddOption("Singing");
                            GOpt.AddOption("AllShouting");
                            GOpt.AcceptNothing(false);

                            GOpt.Get();
                            effort = GOpt.OptionIndex() - 1;
                        }
                        continue;
                    }
                    else if (GR == Rhino.Input.GetResult.Object)
                    {
                        for (int i = 0; i < GO.ObjectCount; i++)
                        {
                            Rhino.DocObjects.ObjRef obj = GO.Object(i);

                            Rhino.DocObjects.RhinoObject rhObj = doc.Objects.Find(obj.ObjectId);

                            double Area = (rhObj.Geometry as Rhino.Geometry.Brep).GetArea();

                            rhObj.Attributes.Name = "Acoustical Source";
                            rhObj.Geometry.SetUserString("SourceType", "");

                            double[] SPL = new double[] { 120, 120, 120, 120, 120, 120, 120, 120 };

                            if (type == "Crowd")
                            {
                                //double mod = (effort < 3) ? .5 : 1;

                                //Correct for tightly packed spaces, and competing speech.
                                //if (Area / (Men + Women + Kids) < 3.0f)
                                //{
                                //    //In overcrowded scenarios, vocal effort escalates as such:
                                //    //whispering becomes conversation.
                                //    //conversation becomes competing conversation.
                                //    //competing conversation becomes shouting.
                                //    //Singing stays singing... I'm pretty sure experienced singers wouldn't start shouting...
                                //    if (effort < 2) effort++;
                                //    else effort = 4;
                                //}

                                for (int oct = 0; oct < 8; oct++)
                                {
                                    double Power = Men * Math.Pow(10, Males[effort][oct] / 10) + Women * Math.Pow(10, Females[effort][oct] / 10) + Kids * Math.Pow(10, Children[effort][oct] / 10);
                                    //Power /= (Area);
                                    SPL[oct] = 10 * Math.Log10(Power) + 11;
                                }
                            }
                            else
                            {
                                Rhino.Input.RhinoGet.GetNumber("62.5 Hz. Sound Power Level", true, ref SPL[0]);
                                Rhino.Input.RhinoGet.GetNumber("125 Hz. Sound Power Level", true, ref SPL[1]);
                                Rhino.Input.RhinoGet.GetNumber("250 Hz. Sound Power Level", true, ref SPL[2]);
                                Rhino.Input.RhinoGet.GetNumber("500 Hz. Sound Power Level", true, ref SPL[3]);
                                Rhino.Input.RhinoGet.GetNumber("1000 Hz. Sound Power Level", true, ref SPL[4]);
                                Rhino.Input.RhinoGet.GetNumber("2000 Hz. Sound Power Level", true, ref SPL[5]);
                                Rhino.Input.RhinoGet.GetNumber("4000 Hz. Sound Power Level", true, ref SPL[6]);
                                Rhino.Input.RhinoGet.GetNumber("8000 Hz. Sound Power Level", true, ref SPL[7]);
                            }

                            rhObj.Geometry.SetUserString("SWL", Utilities.PachTools.EncodeSourcePower(SPL));
                            rhObj.Geometry.SetUserString("Phase", "0;0;0;0;0;0;0;0");
                            doc.Objects.ModifyAttributes(rhObj, rhObj.Attributes, true);

                            m_source_conduit.SetSource(rhObj);
                        }

                        doc.Views.Redraw();
                        return Result.Success;
                    }
                    else return Result.Cancel;
                } while (true);
            }
        }

        [System.Runtime.InteropServices.Guid("8F2F9D3E-9A31-4C37-9A6E-7D89386B6B9E")]
        public class PachSteerableArraySourceCommand : Command
        {
            public override string EnglishName
            {
                get { return "Pach_Steerable_Array_Source"; }
            }

            protected override Result RunCommand(Rhino.RhinoDoc doc, RunMode mode)
            {
                Rhino.DocObjects.ObjRef[] objRefs;

                Result rc = Rhino.Input.RhinoGet.GetMultipleObjects(
                    "Select source objects to assemble into a steerable speaker array...",
                    false,
                    Rhino.DocObjects.ObjectType.Point,
                    out objRefs);

                if (rc != Result.Success || objRefs == null || objRefs.Length == 0) return rc;

                List<Rhino.DocObjects.RhinoObject> sources =
                    new List<Rhino.DocObjects.RhinoObject>();

                for (int i = 0; i < objRefs.Length; i++)
                {
                    Rhino.DocObjects.RhinoObject obj = objRefs[i].Object();

                    if (obj == null || obj.Geometry == null) continue;
                    if (obj.Attributes.Name != "Acoustical Source") continue;

                    sources.Add(obj);
                }

                if (sources.Count == 0)
                {
                    Rhino.RhinoApp.WriteLine("No acoustical source objects selected.");
                    return Result.Cancel;
                }

                string groupLabel = ArraySourceConstruction.NextArrayLabel(doc);
                rc = Rhino.Input.RhinoGet.GetString("Array label", true, ref groupLabel);

                if (rc != Result.Success) return rc;

                bool sortByElevation = true;
                Rhino.Input.RhinoGet.GetBool("Sort elements by elevation before labeling?", true, "No", "Yes", ref sortByElevation);

                if (sortByElevation)
                {
                    sources.Sort((a, b) =>
                    {
                        double az = SourcePoint(a).Z;
                        double bz = SourcePoint(b).Z;
                        return bz.CompareTo(az);
                    });
                }

                Guid arrayGroup = Guid.NewGuid();
                List<Guid> groupIds = new List<Guid>();

                for (int i = 0; i < sources.Count; i++)
                {
                    Rhino.DocObjects.RhinoObject obj = sources[i];
                    AssignSteerableArrayMetadata(obj, arrayGroup, groupLabel, i);
                    groupIds.Add(obj.Id);
                    if (obj == null) continue;
                    bool found = false;
                    foreach (System.Guid id in SourceConduit.Instance.UUID)
                    {
                        if (id == obj.Id)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found) SourceConduit.Instance.SetSource(obj);
                    Rhino.RhinoDoc.ActiveDoc.Views.Redraw();
                }

                // Rhino group for convenient selection.
                string rhinoGroupName = "Pachyderm Steerable Array " + groupLabel;
                int groupIndex = doc.Groups.FindName(rhinoGroupName) == null ? doc.Groups.Add(rhinoGroupName, groupIds) : doc.Groups.Add(groupIds);
                doc.Views.Redraw();
                Rhino.RhinoApp.WriteLine( "Created Steerable speaker array {0} with {1} elements.", groupLabel, sources.Count);
                return Result.Success;
            }

            internal static void AssignSteerableArrayMetadata(Rhino.DocObjects.RhinoObject obj, Guid arrayGroup, string groupLabel, int elementIndex)
            {
                string suffix = AlphabeticSuffix(elementIndex);
                string label = groupLabel + suffix;

                obj.Geometry.SetUserString("ArrayGroup", arrayGroup.ToString());
                obj.Geometry.SetUserString("ArrayMode", "Steerable");
                obj.Geometry.SetUserString("ArrayControlMode", "Line");
                obj.Geometry.SetUserString("ArrayGroupLabel", groupLabel);
                obj.Geometry.SetUserString("ArrayElementIndex", elementIndex.ToString());
                obj.Geometry.SetUserString("ArrayElementSuffix", suffix);
                obj.Geometry.SetUserString("SourceLabel", label);

                // Important:
                // Existing "Cluster" means collapsed/inSteerable SourceCluster.
                // Speaker arrays use coherent element paths and a composite ray-tracing balloon.
                obj.Geometry.SetUserString("Cluster", null);

                if (string.IsNullOrWhiteSpace(obj.Geometry.GetUserString("ArrayPhaseOctaveDeg")))
                {
                    obj.Geometry.SetUserString("ArrayPhaseOctaveDeg", "0;0;0;0;0;0;0;0");
                }

                if (string.IsNullOrWhiteSpace(obj.Geometry.GetUserString("ArrayDelayOctaveMs")))
                {
                    obj.Geometry.SetUserString("ArrayDelayOctaveMs", "0;0;0;0;0;0;0;0");
                }

                if (string.IsNullOrWhiteSpace(obj.Geometry.GetUserString("ArrayGainOctaveDb")))
                {
                    obj.Geometry.SetUserString("ArrayGainOctaveDb", "0;0;0;0;0;0;0;0");
                }

                if (string.IsNullOrWhiteSpace(obj.Geometry.GetUserString("Delay")))
                {
                    obj.Geometry.SetUserString("Delay", "0");
                }
            }

            private static Rhino.Geometry.Point3d SourcePoint(Rhino.DocObjects.RhinoObject source)
            {
                Rhino.Geometry.Point pt = source.Geometry as Rhino.Geometry.Point;

                if (pt != null)
                {
                    return pt.Location;
                }

                Rhino.Geometry.BoundingBox bbox = source.Geometry.GetBoundingBox(true);
                return bbox.Min;
            }

            private static string AlphabeticSuffix(int index)
            {
                string s = "";

                index++;

                while (index > 0)
                {
                    index--;
                    s = (char)('a' + (index % 26)) + s;
                    index /= 26;
                }

                return s;
            }

        }

        [System.Runtime.InteropServices.Guid("2C93BFD7-B515-4D33-8B9D-25F4A060921B")]
        public class PachSteerableArrayControlCommand : Command
        {
            public override string EnglishName
            {
                get { return "Pach_Steerable_Array_Control"; }
            }

            protected override Result RunCommand(Rhino.RhinoDoc doc, RunMode mode)
            {
                Rhino.Input.Custom.GetObject go = new Rhino.Input.Custom.GetObject();
                go.SetCommandPrompt("Select steerable speaker array group...");
                go.GeometryFilter = Rhino.DocObjects.ObjectType.Point;
                go.GroupSelect = true;
                go.SubObjectSelect = false;
                go.EnablePreSelect(true, true);
                go.DeselectAllBeforePostSelect = true;
                go.EnableClearObjectsOnEntry(false);
                go.EnableUnselectObjectsOnExit(false);

                Rhino.Input.GetResult gr = go.GetMultiple(1, 0);

                if (gr != Rhino.Input.GetResult.Object)
                {
                    return Result.Cancel;
                }

                List<Rhino.DocObjects.RhinoObject> picked = new List<Rhino.DocObjects.RhinoObject>();

                for (int i = 0; i < go.ObjectCount; i++)
                {
                    Rhino.DocObjects.RhinoObject obj = go.Object(i).Object();

                    if (obj == null || obj.Geometry == null) continue;
                    if (obj.Attributes.Name != "Acoustical Source") continue;

                    picked.Add(obj);
                }

                if (picked.Count == 0)
                {
                    Rhino.RhinoApp.WriteLine("No acoustical source objects selected.");
                    return Result.Cancel;
                }

                string arrayGroup = "";

                for (int i = 0; i < picked.Count; i++)
                {
                    string modeString = picked[i].Geometry.GetUserString("ArrayMode");
                    string groupString = picked[i].Geometry.GetUserString("ArrayGroup");

                    if (modeString == "Steerable" && !string.IsNullOrWhiteSpace(groupString))
                    {
                        arrayGroup = groupString;
                        break;
                    }
                }

                if (string.IsNullOrWhiteSpace(arrayGroup))
                {
                    Rhino.RhinoApp.WriteLine("Selected objects are not part of a steerable array.");
                    return Result.Cancel;
                }

                List<Rhino.DocObjects.RhinoObject> elements = CollectSteerableArrayElementsFromSelection(doc, picked, arrayGroup);

                if (elements.Count == 0)
                {
                    Rhino.RhinoApp.WriteLine("No source elements were found for this steerable array.");
                    return Result.Cancel;
                }

                elements.Sort((a, b) =>
                {
                    int ai = 0;
                    int bi = 0;

                    int.TryParse(a.Geometry.GetUserString("ArrayElementIndex"), out ai);
                    int.TryParse(b.Geometry.GetUserString("ArrayElementIndex"), out bi);

                    return ai.CompareTo(bi);
                });

                doc.Objects.UnselectAll();

                for (int i = 0; i < elements.Count; i++)
                {
                    elements[i].Select(true);
                    bool found = false;

                    foreach (System.Guid id in SourceConduit.Instance.UUID)
                    {
                        if (id == elements[i].Id)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found) SourceConduit.Instance.SetSource(elements[i]);
                }

                doc.Views.Redraw();

                Pach_ArrayControl form = new Pach_ArrayControl(elements);
                form.Show();

                return Result.Success;
            }

            private static List<Rhino.DocObjects.RhinoObject> CollectSteerableArrayElementsFromSelection(Rhino.RhinoDoc doc, List<Rhino.DocObjects.RhinoObject> picked, string arrayGroup)
            {
                List<Rhino.DocObjects.RhinoObject> elements = new List<Rhino.DocObjects.RhinoObject>();
                HashSet<System.Guid> ids = new HashSet<System.Guid>();

                for (int i = 0; i < picked.Count; i++)
                {
                    Rhino.DocObjects.RhinoObject obj = picked[i];

                    if (obj == null || obj.Geometry == null) continue;
                    if (obj.Attributes.Name != "Acoustical Source") continue;
                    if (obj.Geometry.GetUserString("ArrayMode") != "Steerable") continue;
                    if (obj.Geometry.GetUserString("ArrayGroup") != arrayGroup) continue;

                    if (ids.Add(obj.Id)) elements.Add(obj);
                }

                // Then expand from the Rhino group memberships of the picked objects.
                for (int i = 0; i < picked.Count; i++)
                {
                    Rhino.DocObjects.RhinoObject seed = picked[i];
                    if (seed == null) continue;
                    int[] groupList = seed.Attributes.GetGroupList();
                    if (groupList == null) continue;

                    for (int g = 0; g < groupList.Length; g++)
                    {
                        RhinoObject[] members = doc.Groups.GroupMembers(groupList[g]);
                        if (members == null) continue;

                        for (int m = 0; m < members.Length; m++)
                        {
                            Rhino.DocObjects.RhinoObject obj = doc.Objects.FindId(members[m].Id);

                            if (obj == null || obj.Geometry == null) continue;
                            if (obj.Attributes.Name != "Acoustical Source") continue;
                            if (obj.Geometry.GetUserString("ArrayMode") != "Steerable") continue;
                            if (obj.Geometry.GetUserString("ArrayGroup") != arrayGroup) continue;

                            if (ids.Add(obj.Id)) elements.Add(obj);
                        }
                    }
                }
                return elements;
            }
        }

        [System.Runtime.InteropServices.Guid("3F0882FB-2DD9-46BA-9A8D-079EFEFF2F54")]
        public class Pach_HumanSource_Object : Command
        {
            ///<summary> 
            /// Rhino tracks commands by their unique ID. Every command must have a unique id. 
            /// The Guid created by the project wizard is unique. You can create more Guids using 
            /// the "Create Guid" tool in the Tools menu. 
            ///</summary> 
            ///<returns>The id for this command</returns> 
            public Pach_HumanSource_Object()
            {
                // Rhino only creates one instance of each command class defined in a
                // plug-in, so it is safe to store a refence in a static property.
                Instance = this;
            }

            ///<summary>The only instance of this command.</summary>
            public static Pach_HumanSource_Object Instance
            {
                get;
                private set;
            }

            ///<returns>The command name as it appears on the Rhino command line</returns> 
            public override string EnglishName
            {
                get
                {
                    return "Insert_SpeakingPerson";
                }
            }

            ///<summary> This gets called when when the user runs this command.</summary> 
            protected override Result RunCommand(RhinoDoc doc, Rhino.Commands.RunMode mode)
            {
                SourceConduit m_source_conduit = SourceConduit.Instance;

                Rhino.Geometry.Point3d Pt;

                Rhino.Input.RhinoGet.GetPoint("Select Location of speaker's mouth...", false, out Pt);

                Rhino.Input.Custom.GetOption GOpt_type = new Rhino.Input.Custom.GetOption();
                Rhino.Input.Custom.GetOption GOpt_act = new Rhino.Input.Custom.GetOption();

                GOpt_type.SetCommandPrompt("Pick what kind of speaker this is...");
                GOpt_type.AddOption("Man");
                GOpt_type.AddOption("Woman");
                GOpt_type.AddOption("Child");
                GOpt_type.AcceptNothing(false);
                GOpt_type.Get();

                Rhino.Input.Custom.GetOption GOpt = new Rhino.Input.Custom.GetOption();
                GOpt_act.SetCommandPrompt("Pick the best descriptor of vocal effort...");
                GOpt_act.AddOption("SoftOrWhispered");
                GOpt_act.AddOption("Conversation");
                GOpt_act.AddOption("CompetingConversation");
                GOpt_act.AddOption("Singing");
                GOpt_act.AddOption("Shouting");
                GOpt_act.AcceptNothing(false);
                GOpt_act.Get();

                double[] SPL = new double[0];

                switch (GOpt_type.OptionIndex())
                {
                    case 0:
                        SPL = Utilities.AcousticalMath.Males[GOpt_act.OptionIndex() - 1];
                        break;
                    case 1:
                        SPL = Utilities.AcousticalMath.Females[GOpt_act.OptionIndex() - 1];
                        break;
                    case 2:
                        SPL = Utilities.AcousticalMath.Children[GOpt_act.OptionIndex() - 1];
                        break;
                }

                Rhino.DocObjects.RhinoObject rhObj = doc.Objects.Find(doc.Objects.AddPoint(Pt));
                rhObj.Attributes.Name = "Acoustical Source";
                rhObj.Geometry.SetUserString("SourceType", "0");
                for (int i = 0; i < 8; i++) SPL[i] += 11;
                rhObj.Geometry.SetUserString("SWL", Utilities.PachTools.EncodeSourcePower(SPL));
                rhObj.Geometry.SetUserString("Phase", "0;0;0;0;0;0;0;0");
                doc.Objects.ModifyAttributes(rhObj, rhObj.Attributes, true);

                m_source_conduit.SetSource(rhObj);
                doc.Views.Redraw();

                Rhino.RhinoApp.WriteLine("Apologies, but at this time, human sources are treated as omnidirectional, which is great if you are trying to ");
                Rhino.RhinoApp.WriteLine("characterize speech, but not so good if you are trying to simulate an exact individual in the act of speaking...");
                Rhino.RhinoApp.WriteLine("If you happen to know of a good database with human speech directivity, or would otherwise like to contribute, please let me know. --Arthur");

                return Result.Success;
            }
        }

        [System.Runtime.InteropServices.Guid("7E8161BC-118B-47D2-915A-06A97599266B")]
        public class Pach_LineSource_Object : Command
        {
            ///<summary> 
            /// Rhino tracks commands by their unique ID. Every command must have a unique id. 
            /// The Guid created by the project wizard is unique. You can create more Guids using 
            /// the "Create Guid" tool in the Tools menu. 
            ///</summary> 
            ///<returns>The id for this command</returns> 
            public Pach_LineSource_Object()
            {
                // Rhino only creates one instance of each command class defined in a
                // plug-in, so it is safe to store a refence in a static property.
                Instance = this;
            }

            ///<summary>The only instance of this command.</summary>
            public static Pach_LineSource_Object Instance
            {
                get;
                private set;
            }

            ///<returns>The command name as it appears on the Rhino command line</returns> 
            public override string EnglishName
            {
                get
                {
                    return "Insert_LineSource";
                }
            }

            ///<summary> This gets called when when the user runs this command.</summary> 
            protected override Result RunCommand(RhinoDoc doc, Rhino.Commands.RunMode mode)
            {
                SourceConduit m_source_conduit = SourceConduit.Instance;

                Rhino.Input.Custom.GetObject GO = new Rhino.Input.Custom.GetObject();
                GO.SetCommandPrompt("Select source curve...");
                GO.GeometryFilter = Rhino.DocObjects.ObjectType.Curve;
                GO.AddOption("TrafficWelsh");
                GO.AddOption("TrafficFHWA");
                GO.AddOption("Aircraft");
                GO.AddOption("RailISO");
                GO.AddOption("Custom");
                //GO.AddOptionList("SourceType", new List<string>() { "TrafficWelshStandard", "TrafficFHWA Standard", "Custom" }, 2);
                GO.GroupSelect = false;
                GO.SubObjectSelect = false;
                GO.EnableClearObjectsOnEntry(false);
                GO.EnableUnselectObjectsOnExit(false);
                GO.DeselectAllBeforePostSelect = false;

                int pavement = 0;
                double SPLW = 0;
                double[] SWL = new double[] { 120, 120, 120, 120, 120, 120, 120, 120 };
                double[] Veh = new double[5];
                double velocity = 83;
                double delta = 45;
                double choice = 0;
                for (; ; )
                {
                    Rhino.Input.GetResult GR = GO.GetMultiple(1, 1);
                    int type = GO.OptionIndex();
                    if (GR == Rhino.Input.GetResult.Option)
                    {
                        choice = (int)type;
                        //type = GO.Option().EnglishName;
                        if (type == 1)//"Traffic (Welsh Standard)")
                        {
                            Rhino.Input.RhinoGet.GetNumber("Input basis road sound pressure level at 1 m from street...", false, ref SPLW);
                            SPLW += 8;
                            SWL = Utilities.StandardConstructions.Vehicle_Noise.FHWA_Welsh_SoundPower(SPLW);
                        }
                        else if (type == 2)//"Traffic (FHWA Standard)")
                        {
                            Rhino.Input.RhinoGet.GetNumber("Enter the speed of traffic on this road (in kph)...", false, ref velocity);

                            ///Pavement
                            Rhino.Input.Custom.GetOption GOpt = new Rhino.Input.Custom.GetOption();
                            GOpt.SetCommandPrompt("Pavement type...");
                            GOpt.AddOption("Average_DGAC_PCC)");
                            GOpt.AddOption("DGAC_Asphalt");
                            GOpt.AddOption("PCC_Concrete");
                            GOpt.AddOption("OGAC_OpenGradedAsphalt");
                            GOpt.AcceptNothing(false);
                            GOpt.Get();
                            pavement = GOpt.OptionIndex();

                            ///Vehicle tallies
                            Rhino.Input.RhinoGet.GetNumber("Enter the number of automobiles per hour...", false, ref Veh[0]);
                            Rhino.Input.RhinoGet.GetNumber("Enter the number of medium trucks per hour...", false, ref Veh[1]);
                            Rhino.Input.RhinoGet.GetNumber("Enter the number of heavy trucks per hour...", false, ref Veh[2]);
                            Rhino.Input.RhinoGet.GetNumber("Enter the number of buses per hour...", false, ref Veh[3]);
                            Rhino.Input.RhinoGet.GetNumber("Enter the number of motorcycles per hour...", false, ref Veh[4]);

                            bool throttle = false;
                            int t = 0;
                            Rhino.Input.RhinoGet.GetBool("Full throttle?", false, "Yes", "No", ref throttle);

                            SWL = Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.FHWA_TNM30_SoundPower(velocity, pavement, (int)Veh[0], (int)Veh[1], (int)Veh[2], (int)Veh[3], (int)Veh[4], throttle);
                        }
                        else if (type == 3)//"Aircraft")
                        {
                            // Modern Aircraft Noise Source Configuration per ICAO/ECAC Standards

                            // 1. Aircraft Category Selection per ICAO Annex 16
                            Rhino.Input.Custom.GetOption GOpt_category = new Rhino.Input.Custom.GetOption();
                            GOpt_category.SetCommandPrompt("Select Aircraft Category (ICAO Classification - MTOW = Maximum Takeoff Weight)");
                            GOpt_category.AddOption("Light");        // MTOW ≤ 19,000 lbs
                            GOpt_category.AddOption("Medium");       // 19,000-300,000 lbs
                            GOpt_category.AddOption("Heavy");        // 300,000-661,000 lbs  
                            GOpt_category.AddOption("SuperHeavy");   // > 661,000 lbs
                            GOpt_category.AcceptNothing(false);

                            // Display helpful information about aircraft categories
                            Rhino.RhinoApp.WriteLine("Aircraft Category Guidelines (ICAO Annex 16):");
                            Rhino.RhinoApp.WriteLine("Light (≤19,000 lbs): Cessna 172, Citation Mustang, King Air 90, Diamond DA40");
                            Rhino.RhinoApp.WriteLine("Medium (19,000-300,000 lbs): Embraer E-Jets, CRJ series, Boeing 737, Airbus A320");
                            Rhino.RhinoApp.WriteLine("Heavy (300,000-661,000 lbs): Boeing 767/777-200, Airbus A330/A350, C-130 Hercules");
                            Rhino.RhinoApp.WriteLine("SuperHeavy (>661,000 lbs): Boeing 747/777-300ER, Airbus A380, C-5 Galaxy, An-225");

                            GOpt_category.Get();
                            Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category aircraft_category =
                                (Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category)(GOpt_category.OptionIndex() - 1);

                            // Display selected category with examples
                            string selectedCategory = aircraft_category.ToString();
                            string examples = "";
                            switch (aircraft_category)
                            {
                                case Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category.Light:
                                    examples = "Examples: General aviation aircraft, small business jets, training aircraft";
                                    break;
                                case Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category.Medium:
                                    examples = "Examples: Regional jets, narrow-body airliners, medium business jets";
                                    break;
                                case Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category.Heavy:
                                    examples = "Examples: Wide-body aircraft, large commercial jets, military transports";
                                    break;
                                case Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category.SuperHeavy:
                                    examples = "Examples: Jumbo jets, very large cargo aircraft, strategic airlifters";
                                    break;
                            }
                            Rhino.RhinoApp.WriteLine($"Selected: {selectedCategory} - {examples}");
                            aircraft_category = (Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category)(GOpt_category.OptionIndex() - 1);

                            // 2. Engine Type Selection per ICAO Doc 9501
                            Rhino.Input.Custom.GetOption GOpt_engine = new Rhino.Input.Custom.GetOption();
                            GOpt_engine.SetCommandPrompt("Select Engine Technology Type");
                            GOpt_engine.AddOption("Turboprop");     // Propeller-driven
                            GOpt_engine.AddOption("Turbojet");      // Pure jet
                            GOpt_engine.AddOption("Turbofan");      // Modern commercial standard
                            GOpt_engine.AddOption("Electric");      // Emerging technology

                            // Display engine type information
                            Rhino.RhinoApp.WriteLine("Engine Type Characteristics:");
                            Rhino.RhinoApp.WriteLine("Turboprop: Propeller-driven, efficient at lower speeds, lower noise at low frequencies");
                            Rhino.RhinoApp.WriteLine("Turbojet: Pure jet exhaust, high-speed capability, emphasizes high-frequency noise");
                            Rhino.RhinoApp.WriteLine("Turbofan: Fan-assisted, modern commercial standard, balanced noise spectrum");
                            Rhino.RhinoApp.WriteLine("Electric: Emerging technology, significantly quieter across all frequencies");

                            GOpt_engine.AcceptNothing(false);
                            GOpt_engine.Get();
                            Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Engine_Type engine_type =
                                (Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Engine_Type)(GOpt_engine.OptionIndex() - 1);

                            // Display selected engine type
                            Rhino.RhinoApp.WriteLine($"Selected Engine Type: {engine_type}");

                            // 3. Flight Phase Selection per FAA Order 1050.1F
                            Rhino.Input.Custom.GetOption GOpt_phase = new Rhino.Input.Custom.GetOption();
                            GOpt_phase.SetCommandPrompt("Select Flight Phase");
                            GOpt_phase.AddOption("Takeoff");        // High thrust, climbing
                            GOpt_phase.AddOption("Climb");          // Reduced thrust, continued ascent
                            GOpt_phase.AddOption("Cruise");         // Nominal thrust, level flight
                            GOpt_phase.AddOption("Approach");       // Variable thrust, descending
                            GOpt_phase.AddOption("Landing");        // Low thrust, final approach

                            // Display flight phase information
                            Rhino.RhinoApp.WriteLine("Flight Phase Characteristics:");
                            Rhino.RhinoApp.WriteLine("Takeoff: Maximum thrust, steep climb angle, highest noise levels");
                            Rhino.RhinoApp.WriteLine("Climb: Reduced thrust, moderate climb angle, decreasing noise");
                            Rhino.RhinoApp.WriteLine("Cruise: Nominal thrust, level flight, steady noise levels");
                            Rhino.RhinoApp.WriteLine("Approach: Variable thrust, descending flight path, moderate noise");
                            Rhino.RhinoApp.WriteLine("Landing: Low thrust, shallow descent, configuration noise dominant");

                            GOpt_phase.AcceptNothing(false);
                            GOpt_phase.Get();
                            Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase flight_phase =
                                (Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase)(GOpt_phase.OptionIndex() - 1);

                            // Display selected flight phase
                            Rhino.RhinoApp.WriteLine($"Selected Flight Phase: {flight_phase}");
                            // 4. Aircraft Operational Parameters
                            double aircraft_speed_kts = 150.0; // Default cruise speed
                            double reference_noise_level = 85.0; // Default reference level in dB(A)
                            double altitude_ft = 1000.0; // Default altitude
                            double flight_path_angle_deg = 0.0; // Default level flight

                            // Get aircraft speed
                            Rhino.Input.RhinoGet.GetNumber("Aircraft speed in knots", false, ref aircraft_speed_kts);

                            // Get reference noise level
                            Rhino.Input.RhinoGet.GetNumber("Reference noise level in dB(A)", false, ref reference_noise_level);

                            // Get operational altitude
                            Rhino.Input.RhinoGet.GetNumber("Aircraft altitude in feet", false, ref altitude_ft);

                            // Get flight path angle for takeoff/approach operations
                            if (flight_phase == Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase.Takeoff ||
                                flight_phase == Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase.Climb)
                            {
                                flight_path_angle_deg = 15.0; // Default climb angle
                                Rhino.Input.RhinoGet.GetNumber("Flight path angle in degrees (positive = climbing)", false, ref flight_path_angle_deg);
                            }
                            else if (flight_phase == Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase.Approach ||
                                     flight_phase == Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase.Landing)
                            {
                                flight_path_angle_deg = -3.0; // Default approach angle
                                Rhino.Input.RhinoGet.GetNumber("Flight path angle in degrees (negative = descending)", false, ref flight_path_angle_deg);
                            }

                            // 5. Flight Direction Vector (derived from curve direction)
                            // This will be calculated from the curve geometry in the source creation

                            // Calculate enhanced sound power spectrum using modern standards
                            SWL = Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Enhanced_Aircraft_SoundPower(aircraft_category, engine_type, flight_phase, reference_noise_level, aircraft_speed_kts, altitude_ft);

                            // Store enhanced aircraft parameters for line source creation
                            velocity = aircraft_speed_kts * 0.514444; // Convert to m/s for storage
                            delta = flight_path_angle_deg; // Store flight path angle

                            // Display information about the enhanced modeling
                            Rhino.RhinoApp.WriteLine("Enhanced Aircraft Noise Source Configuration:");
                            Rhino.RhinoApp.WriteLine($"Category: {aircraft_category} | Engine: {engine_type} | Phase: {flight_phase}");
                            Rhino.RhinoApp.WriteLine($"Speed: {aircraft_speed_kts:F1} kts | Altitude: {altitude_ft:F0} ft | Path Angle: {flight_path_angle_deg:F1}°");
                            Rhino.RhinoApp.WriteLine("Based on ICAO Annex 16, ECAC Doc 29, and FAA Order 1050.1F standards");
                        }

                        else if (type == 4)//"Rail (ISO 3095)")
                        {
                            // Rail Noise Source Configuration per ISO 3095 and FTA Standards

                            // 1. Rail Vehicle Type Selection per ISO 3095
                            Rhino.Input.Custom.GetOption GOpt_vehicle = new Rhino.Input.Custom.GetOption();
                            GOpt_vehicle.SetCommandPrompt("Select Rail Vehicle Type (ISO 3095 Classification)");
                            GOpt_vehicle.AddOption("LightRail");      // Light rail, trams, streetcars
                            GOpt_vehicle.AddOption("PassengerTrain"); // Passenger trains, commuter rail
                            GOpt_vehicle.AddOption("FreightTrain");   // Freight trains, cargo
                            GOpt_vehicle.AddOption("HighSpeedRail");  // High-speed passenger trains
                            GOpt_vehicle.AddOption("Subway");         // Underground/metro systems
                            GOpt_vehicle.AcceptNothing(false);

                            // Display rail vehicle information
                            Rhino.RhinoApp.WriteLine("Rail Vehicle Type Guidelines (ISO 3095:2013):");
                            Rhino.RhinoApp.WriteLine("LightRail: Trams, streetcars, light rail transit (LRT) systems");
                            Rhino.RhinoApp.WriteLine("PassengerTrain: Commuter trains, intercity passenger service");
                            Rhino.RhinoApp.WriteLine("FreightTrain: Cargo trains, freight locomotives with cars");
                            Rhino.RhinoApp.WriteLine("HighSpeedRail: High-speed passenger trains (>200 km/h)");
                            Rhino.RhinoApp.WriteLine("Subway: Underground metro, subway, rapid transit systems");

                            GOpt_vehicle.Get();
                            Vehicle_Noise.Rail_Vehicle_Type vehicle_type = (Vehicle_Noise.Rail_Vehicle_Type)(GOpt_vehicle.OptionIndex() - 1);

                            // 2. Track Type Selection per FTA Guidelines
                            Rhino.Input.Custom.GetOption GOpt_track = new Rhino.Input.Custom.GetOption();
                            GOpt_track.SetCommandPrompt("Select Track/Rail Type");
                            GOpt_track.AddOption("ContinuousWelded");    // Modern continuous welded rail
                            GOpt_track.AddOption("JointedRail");         // Traditional jointed rail
                            GOpt_track.AddOption("EmbeddedRail");        // Embedded in concrete/asphalt
                            GOpt_track.AddOption("ElevatedStructure");   // On bridges/elevated structures
                            GOpt_track.AddOption("SpecialTrackwork");    // Switches, crossings, etc.
                            GOpt_track.AcceptNothing(false);

                            // Display track type information
                            Rhino.RhinoApp.WriteLine("Track Type Characteristics:");
                            Rhino.RhinoApp.WriteLine("ContinuousWelded: Modern smooth rail, lower noise at joints");
                            Rhino.RhinoApp.WriteLine("JointedRail: Traditional rail with joints, higher impact noise");
                            Rhino.RhinoApp.WriteLine("EmbeddedRail: Rail embedded in street surface, urban applications");
                            Rhino.RhinoApp.WriteLine("ElevatedStructure: Rail on bridges/viaducts, structural noise effects");
                            Rhino.RhinoApp.WriteLine("SpecialTrackwork: Switches, crossings, turnouts - higher noise levels");

                            GOpt_track.Get();
                            Vehicle_Noise.Track_Type track_type = (Vehicle_Noise.Track_Type)(GOpt_track.OptionIndex() - 1);

                            // 3. Operating Conditions
                            velocity = 80.0; // Default speed
                            double train_length_m = 100.0; // Default train length
                            int num_cars = 4; // Default number of cars
                            bool horn_warning = false; // Horn/whistle usage

                            // Get operational parameters
                            Rhino.Input.RhinoGet.GetNumber("Velocity", false, ref velocity);
                            Rhino.Input.RhinoGet.GetNumber("Train length in meters", false, ref train_length_m);
                            Rhino.Input.RhinoGet.GetInteger("Number of cars/units", true, ref num_cars);
                            Rhino.Input.RhinoGet.GetBool("Horn/whistle operation?", false, "Yes", "No", ref horn_warning);

                            // Calculate rail noise spectrum using ISO 3095 methodology
                            SWL = Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.ISO3095_Rail_SoundPower(
                                vehicle_type,
                                track_type,
                                velocity,
                                train_length_m,
                                num_cars,
                                horn_warning);

                            // Store parameters
                            velocity /= 3.6; // Convert to m/s for storage
                            delta = 0.0; // Level operation for rail

                            // Display configuration summary
                            Rhino.RhinoApp.WriteLine("Rail Noise Source Configuration:");
                            Rhino.RhinoApp.WriteLine($"Vehicle: {vehicle_type} | Track: {track_type}");
                            Rhino.RhinoApp.WriteLine($"Speed: {velocity:F1} km/h | Length: {train_length_m:F0} m | Cars: {num_cars}");
                            Rhino.RhinoApp.WriteLine($"Horn Operation: {(horn_warning ? "Yes" : "No")}");
                            Rhino.RhinoApp.WriteLine("Based on ISO 3095:2013 and FTA Transit Noise Guidelines");
                        }
                    }
                    else if (GR == Rhino.Input.GetResult.Object)
                    {
                        for (int i = 0; i < GO.ObjectCount; i++)
                        {
                            Rhino.DocObjects.ObjRef obj = GO.Object(i);

                            Rhino.DocObjects.RhinoObject rhObj = doc.Objects.Find(obj.ObjectId);

                            rhObj.Attributes.Name = "Acoustical Source";

                            if (choice == 1)//"Traffic (Welsh Standard)")
                            {
                                rhObj.Geometry.SetUserString("SourceType", "Traffic (Welsh)");
                                rhObj.Geometry.SetUserString("Velocity", velocity.ToString());
                            }
                            else if (choice == 2)//"Traffic (FWHA Standard)")
                            {
                                rhObj.Geometry.SetUserString("SourceType", "Traffic (FHWA)");
                                rhObj.Geometry.SetUserString("Automobiles", Veh[0].ToString());
                                rhObj.Geometry.SetUserString("Medium_Trucks", Veh[1].ToString());
                                rhObj.Geometry.SetUserString("Heavy_Trucks", Veh[2].ToString());
                                rhObj.Geometry.SetUserString("Buses", Veh[3].ToString());
                                rhObj.Geometry.SetUserString("Motorcycles", Veh[4].ToString());
                                rhObj.Geometry.SetUserString("Velocity", velocity.ToString());
                            }
                            else if (choice == 3)//"Aircraft (Enhanced)")
                            {
                                Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category aircraft_category = Utilities.StandardConstructions.Vehicle_Noise.Aircraft_Category.Medium;
                                Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Engine_Type engine_type = Utilities.StandardConstructions.Vehicle_Noise.Engine_Type.Turbojet;
                                Pachyderm_Acoustic.Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase flight_phase = Utilities.StandardConstructions.Vehicle_Noise.Flight_Phase.Takeoff;
                                double aircraft_speed_kts = 150.0; // Default cruise speed
                                double reference_noise_level = 85.0; // Default reference level in dB(A)
                                double altitude_ft = 1000.0; // Default altitude
                                double flight_path_angle_deg = 0.0; // Default level flight

                                rhObj.Geometry.SetUserString("SourceType", "Aircraft");
                                rhObj.Geometry.SetUserString("AircraftCategory", aircraft_category.ToString());
                                rhObj.Geometry.SetUserString("EngineType", engine_type.ToString());
                                rhObj.Geometry.SetUserString("FlightPhase", flight_phase.ToString());
                                rhObj.Geometry.SetUserString("AircraftSpeed", aircraft_speed_kts.ToString());
                                rhObj.Geometry.SetUserString("ReferenceLevel", reference_noise_level.ToString());
                                rhObj.Geometry.SetUserString("Altitude", altitude_ft.ToString());
                                rhObj.Geometry.SetUserString("FlightPathAngle", flight_path_angle_deg.ToString());
                                rhObj.Geometry.SetUserString("Velocity", velocity.ToString()); // For backward compatibility
                                rhObj.Geometry.SetUserString("delta", delta.ToString()); // For backward compatibility
                            }
                            else if (choice == 4)//"Rail (ISO 3095)")
                            {
                                Utilities.StandardConstructions.Vehicle_Noise.Rail_Vehicle_Type vehicle_type = Utilities.StandardConstructions.Vehicle_Noise.Rail_Vehicle_Type.PassengerTrain;
                                Utilities.StandardConstructions.Vehicle_Noise.Track_Type track_type = Utilities.StandardConstructions.Vehicle_Noise.Track_Type.ContinuousWelded;
                                velocity = 80.0; // Default speed
                                double train_length_m = 100.0; // Default train length
                                int num_cars = 4; // Default number of cars
                                bool horn_warning = false; // Horn/whistle usage
                                rhObj.Geometry.SetUserString("SourceType", "Railway");
                                rhObj.Geometry.SetUserString("VehicleType", vehicle_type.ToString());
                                rhObj.Geometry.SetUserString("TrackType", track_type.ToString());
                                rhObj.Geometry.SetUserString("TrainLength", train_length_m.ToString());
                                rhObj.Geometry.SetUserString("NumCars", num_cars.ToString());
                                rhObj.Geometry.SetUserString("HornOperation", horn_warning.ToString());
                                rhObj.Geometry.SetUserString("Velocity", velocity.ToString());
                            }
                            else
                            {
                                Rhino.Input.RhinoGet.GetNumber("62.5 Hz. Sound Power Level", true, ref SWL[0]);
                                Rhino.Input.RhinoGet.GetNumber("125 Hz. Sound Power Level", true, ref SWL[1]);
                                Rhino.Input.RhinoGet.GetNumber("250 Hz. Sound Power Level", true, ref SWL[2]);
                                Rhino.Input.RhinoGet.GetNumber("500 Hz. Sound Power Level", true, ref SWL[3]);
                                Rhino.Input.RhinoGet.GetNumber("1000 Hz. Sound Power Level", true, ref SWL[4]);
                                Rhino.Input.RhinoGet.GetNumber("2000 Hz. Sound Power Level", true, ref SWL[5]);
                                Rhino.Input.RhinoGet.GetNumber("4000 Hz. Sound Power Level", true, ref SWL[6]);
                                Rhino.Input.RhinoGet.GetNumber("8000 Hz. Sound Power Level", true, ref SWL[7]);
                            }

                            rhObj.Geometry.SetUserString("SWL", Utilities.PachTools.EncodeSourcePower(SWL));
                            rhObj.Geometry.SetUserString("Phase", "0;0;0;0;0;0;0;0");
                            doc.Objects.ModifyAttributes(rhObj, rhObj.Attributes, true);

                            m_source_conduit.SetSource(rhObj);
                            break;
                        }

                        doc.Views.Redraw();
                        return Result.Success;
                    }
                    else return Result.Cancel;
                }
            }
        }

        public partial class Motorsports_LineSource_Command : Command
        {
            private const double GRAVITY = 9.81;

            public override string EnglishName => "Insert_Motorsports_LineSource";

            private enum FiaTrackType
            {
                Grade1,
                Grade2,
                Grade3,
                Grade4,
                Grade5,
                Grade6,
                DragStrip,
                TestTrack,
                LandSpeedRecord,
                OffRoadCompetition
            }

            private enum FhwaBucket
            {
                Automobile,
                MediumTruck,
                HeavyTruck,
                Bus,
                Motorcycle
            }

            private sealed class TrackDefaults
            {
                public string Label;
                public double MinSpeedKph;
                public double MaxSpeedKph;
                public double LateralG;
                public double AccelG;
                public double BrakeG;
                public int DefaultCars;
                public FhwaBucket DefaultBucket;
            }

            private static TrackDefaults Defaults(FiaTrackType type)
            {
                switch (type)
                {
                    case FiaTrackType.Grade1: // F1-ish
                        return new TrackDefaults { Label = "Grade 1", MinSpeedKph = 60, MaxSpeedKph = 370, LateralG = 5.5, AccelG = 1.4, BrakeG = 5.5, DefaultCars = 20, DefaultBucket = FhwaBucket.Motorcycle };

                    case FiaTrackType.Grade2: // F2/F3/WEC-ish
                        return new TrackDefaults { Label = "Grade 2", MinSpeedKph = 60, MaxSpeedKph = 330, LateralG = 4.8, AccelG = 1.1, BrakeG = 5.0, DefaultCars = 22, DefaultBucket = FhwaBucket.Motorcycle };

                    case FiaTrackType.Grade3: // GT / Formula Regional
                        return new TrackDefaults { Label = "Grade 3", MinSpeedKph = 50, MaxSpeedKph = 300, LateralG = 4.0, AccelG = 0.9, BrakeG = 4.5, DefaultCars = 30, DefaultBucket = FhwaBucket.Automobile };

                    case FiaTrackType.Grade4: // F4-ish
                        return new TrackDefaults { Label = "Grade 4", MinSpeedKph = 40, MaxSpeedKph = 260, LateralG = 3.2, AccelG = 0.7, BrakeG = 3.8, DefaultCars = 26, DefaultBucket = FhwaBucket.Automobile };

                    case FiaTrackType.Grade5: // provisional
                        return new TrackDefaults { Label = "Grade 5", MinSpeedKph = 40, MaxSpeedKph = 260, LateralG = 3.2, AccelG = 0.7, BrakeG = 3.8, DefaultCars = 20, DefaultBucket = FhwaBucket.Automobile };

                    case FiaTrackType.Grade6: // rally/off-road facilities
                    case FiaTrackType.OffRoadCompetition:
                        return new TrackDefaults { Label = "Grade 6 / Off-road", MinSpeedKph = 20, MaxSpeedKph = 180, LateralG = 2.2, AccelG = 0.6, BrakeG = 3.0, DefaultCars = 12, DefaultBucket = FhwaBucket.Automobile };

                    case FiaTrackType.DragStrip:
                        // Not a closed-circuit “laps” situation; you can still run it, but you should use PassesPerHour directly.
                        return new TrackDefaults { Label = "Drag strip", MinSpeedKph = 0, MaxSpeedKph = 500, LateralG = 1.2, AccelG = 2.0, BrakeG = 2.0, DefaultCars = 2, DefaultBucket = FhwaBucket.Motorcycle };

                    case FiaTrackType.TestTrack:
                        return new TrackDefaults { Label = "Test track", MinSpeedKph = 20, MaxSpeedKph = 320, LateralG = 3.5, AccelG = 0.8, BrakeG = 4.0, DefaultCars = 10, DefaultBucket = FhwaBucket.Automobile };

                    case FiaTrackType.LandSpeedRecord:
                        return new TrackDefaults { Label = "Land speed", MinSpeedKph = 0, MaxSpeedKph = 600, LateralG = 0.9, AccelG = 0.8, BrakeG = 1.5, DefaultCars = 1, DefaultBucket = FhwaBucket.Motorcycle };

                    default:
                        return new TrackDefaults { Label = "Default", MinSpeedKph = 40, MaxSpeedKph = 260, LateralG = 3.0, AccelG = 0.7, BrakeG = 3.8, DefaultCars = 20, DefaultBucket = FhwaBucket.Automobile };
                }
            }

            protected override Result RunCommand(RhinoDoc doc, RunMode mode)
            {
                SourceConduit m_source_conduit = SourceConduit.Instance;

                RhinoApp.WriteLine("Warning: Standard traffic noise models were not developed for racing vehicles or racing speeds. ");
                RhinoApp.WriteLine("This motorsport source tool is provided as a courtesy only. No accuracy is guaranteed.");
                RhinoApp.WriteLine("\r\n\r\nFor metadata, I’d store something like:");

                // Select the track curve/polycurve
                var go = new GetObject();
                go.SetCommandPrompt("Select the track curve / polycurve");
                go.GeometryFilter = ObjectType.Curve;
                go.SubObjectSelect = false;
                go.Get();
                if (go.CommandResult() != Result.Success) return go.CommandResult();

                var trackCurve = go.Object(0).Curve();
                if (trackCurve == null) return Result.Failure;

                var sourceMode = new GetOption();
                sourceMode.SetCommandPrompt("Motorsport source model (Enter retains FHWA)");
                sourceMode.AddOption("FHWA");
                int operatingOption = sourceMode.AddOption("OperatingStateSpectra");
                sourceMode.AcceptNothing(true);
                var selectedModel = sourceMode.Get();
                if (selectedModel == GetResult.Cancel) return Result.Cancel;
                if (selectedModel == GetResult.Option && sourceMode.OptionIndex() == operatingOption)
                    return RunOperatingStates(doc, trackCurve);

                double trackLength = Utilities.RCPachTools.ModelToMeters(trackCurve.GetLength());
                RhinoApp.WriteLine($"Track length: {trackLength:F0} m ({trackLength / 1000.0:F2} km)");

                // Options
                var opt = new GetOption();
                opt.SetCommandPrompt("FIA Track Line Source Options");

                // Track type list
                var types = new List<string>(Enum.GetNames(typeof(FiaTrackType)));
                int typeIndex = 0;
                opt.AddOptionList("TrackType", types, typeIndex);

                // Pavement (reuse your existing FHWA pavement argument)
                var pavementOpt = new OptionInteger(1, 0, 3);
                opt.AddOptionInteger("PavementType", ref pavementOpt);

                // Control whether we compute passes/hr from lap time (closed circuit) or force a pass rate (drag/testing)
                var useLapPassRate = new OptionToggle(true, "Fixed", "FromLapTime");
                opt.AddOptionToggle("PassRateMode", ref useLapPassRate);

                var passesPerHourOpt = new OptionInteger(600, 1, 200000); // only used if Fixed
                opt.AddOptionInteger("PassesPerHour", ref passesPerHourOpt);

                // Cars on track (only used if FromLapTime)
                var carsOpt = new OptionInteger(25, 1, 200);
                opt.AddOptionInteger("NumberOfCars", ref carsOpt);

                // Duty factor (fraction of hour cars are circulating)
                var dutyOpt = new OptionDouble(1.0, 0.0, 1.0);
                opt.AddOptionDouble("DutyFactor", ref dutyOpt);

                // Vehicle bucket mapping for FHWA_TNM10 call
                var buckets = new List<string>(Enum.GetNames(typeof(FhwaBucket)));
                int bucketIndex = 0;
                opt.AddOptionList("FHWABucket", buckets, bucketIndex);

                // Allow overrides for dynamics
                var latGOpt = new OptionDouble(5.0, 1.0, 7.0);
                opt.AddOptionDouble("LateralG", ref latGOpt);

                var accelGOpt = new OptionDouble(1.0, 0.1, 3.0);
                opt.AddOptionDouble("AccelG", ref accelGOpt);

                var brakeGOpt = new OptionDouble(5.0, 0.5, 7.0);
                opt.AddOptionDouble("BrakeG", ref brakeGOpt);

                // Speed caps
                var minKphOpt = new OptionDouble(40.0, 0.0, 200.0);
                opt.AddOptionDouble("MinSpeedKph", ref minKphOpt);

                var maxKphOpt = new OptionDouble(300.0, 50.0, 800.0);
                opt.AddOptionDouble("MaxSpeedKph", ref maxKphOpt);

                opt.AcceptNothing(true);

                // Prime defaults from Grade1 initially
                ApplyDefaults(FiaTrackType.Grade1, ref carsOpt, ref bucketIndex, ref latGOpt, ref accelGOpt, ref brakeGOpt, ref minKphOpt, ref maxKphOpt);

                double Tlap, passesPerHour, avgSpeedKph, duty;
                double latG, accelG, brakeG, minKph, maxKph;
                int numCars;

                while (true)
                {
                    var res = opt.Get();
                    if (res == Rhino.Input.GetResult.Nothing) break;
                    if (res == Rhino.Input.GetResult.Cancel) return Result.Cancel;

                    // If TrackType changed, refresh defaults (but keep user overrides if they already changed values)
                    if (res == Rhino.Input.GetResult.Option && opt.OptionIndex() >= 0)
                    {
                        var on = opt.Option().EnglishName;

                        typeIndex = opt.Option().CurrentListOptionIndex;
                        if (on == "TrackType") ApplyDefaults((FiaTrackType)typeIndex, ref carsOpt, ref bucketIndex, ref latGOpt, ref accelGOpt, ref brakeGOpt, ref minKphOpt, ref maxKphOpt);
                        // Clear and re-add all options to refresh the display

                        latG = latGOpt.CurrentValue;
                        accelG = accelGOpt.CurrentValue;
                        brakeG = brakeGOpt.CurrentValue;
                        minKph = minKphOpt.CurrentValue;
                        maxKph = maxKphOpt.CurrentValue;

                        // Analyze track -> segments with speeds/throttle
                        var ana = AnalyzeTrackByLength(trackCurve, latG, accelG, brakeG, minKph, maxKph);

                        // Compute lap time from speeds (harmonic mean, correct)
                        Tlap = 0.0;
                        foreach (var seg in ana.Segments)
                        {
                            double v = Math.Max(0.1, seg.AverageSpeedKph / 3.6);
                            Tlap += seg.Length / v;
                        }

                        numCars = carsOpt.CurrentValue;
                        duty = dutyOpt.CurrentValue;

                        // Passes per hour at any point
                        if (useLapPassRate.CurrentValue) // FromLapTime
                        {
                            passesPerHour = (numCars * duty) * (3600.0 / Math.Max(1e-6, Tlap));
                        }
                        else
                        {
                            passesPerHour = passesPerHourOpt.CurrentValue;
                        }

                        avgSpeedKph = (trackLength / Math.Max(1e-6, Tlap)) * 3.6;

                        RhinoApp.WriteLine($"Avg speed (from lap time): {avgSpeedKph:0.0} km/h");
                        passesPerHourOpt.CurrentValue = (int)Math.Ceiling(passesPerHour);

                        opt.ClearCommandOptions();
                        opt.AddOptionList("TrackType", types, typeIndex);
                        opt.AddOptionInteger("PavementType", ref pavementOpt);
                        opt.AddOptionToggle("PassRateMode", ref useLapPassRate);
                        opt.AddOptionInteger("PassesPerHour", ref passesPerHourOpt);
                        opt.AddOptionInteger("NumberOfCars", ref carsOpt);
                        opt.AddOptionDouble("DutyFactor", ref dutyOpt);
                        opt.AddOptionList("FHWABucket", buckets, bucketIndex);
                        opt.AddOptionDouble("LateralG", ref latGOpt);
                        opt.AddOptionDouble("AccelG", ref accelGOpt);
                        opt.AddOptionDouble("BrakeG", ref brakeGOpt);
                        opt.AddOptionDouble("MinSpeedKph", ref minKphOpt);
                        opt.AddOptionDouble("MaxSpeedKph", ref maxKphOpt);

                        if (on == "FHWABucket")
                        {
                            bucketIndex = opt.Option().CurrentListOptionIndex;
                        }
                    }
                }

                var type = (FiaTrackType)typeIndex;
                var dflt = Defaults(type);

                int pavement = pavementOpt.CurrentValue;

                numCars = carsOpt.CurrentValue;
                duty = dutyOpt.CurrentValue;

                latG = latGOpt.CurrentValue;
                accelG = accelGOpt.CurrentValue;
                brakeG = brakeGOpt.CurrentValue;

                minKph = minKphOpt.CurrentValue;
                maxKph = maxKphOpt.CurrentValue;

                var bucket = (FhwaBucket)bucketIndex;

                // Analyze track -> segments with speeds/throttle
                var analysis = AnalyzeTrackByLength(trackCurve, latG, accelG, brakeG, minKph, maxKph);

                // Compute lap time from speeds (harmonic mean, correct)
                Tlap = 0.0;
                foreach (var seg in analysis.Segments)
                {
                    double v = Math.Max(0.1, seg.AverageSpeedKph / 3.6);
                    Tlap += seg.Length / v;
                }

                // Passes per hour at any point
                //double passesPerHour;
                if (useLapPassRate.CurrentValue) // FromLapTime
                {
                    passesPerHour = (numCars * duty) * (3600.0 / Math.Max(1e-6, Tlap));
                }
                else
                {
                    passesPerHour = passesPerHourOpt.CurrentValue;
                }

                avgSpeedKph = (trackLength / Math.Max(1e-6, Tlap)) * 3.6;

                RhinoApp.WriteLine($"\nTrack Type: {type} ({dflt.Label})");
                RhinoApp.WriteLine($"Segments: {analysis.Segments.Count}");
                RhinoApp.WriteLine($"Lap time: {Tlap:0.00} s");
                RhinoApp.WriteLine($"Avg speed (from lap time): {avgSpeedKph:0.0} km/h");
                RhinoApp.WriteLine($"Passes per hour at any point: {passesPerHour:0.0}");

                // Cluster/group setup
                Guid clusterid = Guid.NewGuid();
                List<Guid> segIds = new List<Guid>();

                foreach (var seg in analysis.Segments)
                {
                    // Trim segment curve
                    Curve segCrv = trackCurve.Trim(seg.StartT, seg.EndT);
                    if (segCrv == null) continue;

                    Guid cid = doc.Objects.AddCurve(segCrv);
                    if (cid == Guid.Empty) continue;

                    var rhObj = doc.Objects.Find(cid);
                    if (rhObj == null) continue;

                    // Build the FHWA call counts
                    int autos = 0, med = 0, heavy = 0, bus = 0, moto = 0;
                    int q = (int)Math.Round(passesPerHour);

                    switch (bucket)
                    {
                        case FhwaBucket.Automobile: autos = q; break;
                        case FhwaBucket.MediumTruck: med = q; break;
                        case FhwaBucket.HeavyTruck: heavy = q; break;
                        case FhwaBucket.Bus: bus = q; break;
                        case FhwaBucket.Motorcycle: moto = q; break;
                    }

                    // Compute SWL using your existing standard construction
                    double[] SWL = Utilities.StandardConstructions.Vehicle_Noise.FHWA_TNM10_SoundPower(
                        (int)Math.Round(seg.AverageSpeedKph),
                        pavement,
                        autos, med, heavy, bus,
                        moto,
                        seg.FullThrottle
                    );

                    // Tag the Rhino curve as a Pachyderm “source object”
                    rhObj.Attributes.Name = "Acoustical Source";
                    rhObj.Geometry.SetUserString("SourceType", "FIA_Track_Segment");
                    rhObj.Geometry.SetUserString("SWL", Utilities.PachTools.EncodeSourcePower(SWL));
                    rhObj.Geometry.SetUserString("Phase", "0;0;0;0;0;0;0;0");
                    rhObj.Geometry.SetUserString("Cluster", clusterid.ToString());

                    // Metadata for traceability
                    rhObj.Geometry.SetUserString("FIA_TrackType", type.ToString());
                    rhObj.Geometry.SetUserString("FHWA_Bucket", bucket.ToString());
                    rhObj.Geometry.SetUserString("PassesPerHour", passesPerHour.ToString("F1"));
                    rhObj.Geometry.SetUserString("LapTime_s", Tlap.ToString("F2"));
                    rhObj.Geometry.SetUserString("DutyFactor", duty.ToString("F2"));
                    rhObj.Geometry.SetUserString("NumCars", numCars.ToString());
                    rhObj.Geometry.SetUserString("Pavement", pavement.ToString());

                    rhObj.Geometry.SetUserString("SegmentSpeed", seg.AverageSpeedKph.ToString("F0"));
                    rhObj.Geometry.SetUserString("FullThrottle", seg.FullThrottle.ToString());
                    rhObj.Geometry.SetUserString("SegLen_m", seg.Length.ToString("F2"));

                    doc.Objects.ModifyAttributes(rhObj, rhObj.Attributes, true);
                    m_source_conduit.SetSource(rhObj);

                    segIds.Add(cid);
                }

                if (segIds.Count > 0) doc.Groups.Add(segIds);

                RhinoApp.WriteLine($"\nFIA Track Line Source created.");
                RhinoApp.WriteLine($"  Segments created: {segIds.Count}");
                RhinoApp.WriteLine($"  Cluster ID: {clusterid}");
                RhinoApp.WriteLine($"  SourceType: FIA_Track_Segment");
                doc.Views.Redraw();

                return Result.Success;
            }

            private static void ApplyDefaults(
                FiaTrackType type,
                ref OptionInteger carsOpt,
                ref int bucketIndex,
                ref OptionDouble latGOpt,
                ref OptionDouble accelGOpt,
                ref OptionDouble brakeGOpt,
                ref OptionDouble minKphOpt,
                ref OptionDouble maxKphOpt)
            {
                var d = Defaults(type);
                carsOpt.CurrentValue = d.DefaultCars;
                bucketIndex = (int)d.DefaultBucket;

                latGOpt.CurrentValue = d.LateralG;
                accelGOpt.CurrentValue = d.AccelG;
                brakeGOpt.CurrentValue = d.BrakeG;

                minKphOpt.CurrentValue = d.MinSpeedKph;
                maxKphOpt.CurrentValue = d.MaxSpeedKph;
            }

            private sealed class TrackSegment
            {
                public double StartT;
                public double EndT;
                public double Length;
                public double AverageSpeedKph;
                public bool FullThrottle;
                public List<Motorsport_Operating_State.Leg> OperatingLegs;
                public string SuggestedState;
            }

            private sealed class TrackAnalysis
            {
                public List<TrackSegment> Segments = new List<TrackSegment>();
            }

            // This is a cleaned-up version of your analysis approach:
            // - sample by LENGTH (not domain)
            // - compute raw speed from curvature
            // - apply forward accel constraint and backward brake constraint in kph-space
            // - segment based on speed/curvature changes
            private static TrackAnalysis AnalyzeTrackByLength(
                Curve crv,
                double lateralG,
                double accelG,
                double brakeG,
                double minSpeedKph,
                double maxSpeedKph,
                bool operatingMode = false, bool launchFromRest = false, bool stopAtEnd = false)
            {
                List<Motorsport_Operating_State.Leg> BuildOperatingLegs(double[] parameters, double[] speedKph, int first, int last, double spacing)
                {
                    var legs = new List<Motorsport_Operating_State.Leg>();
                    double time = 0;
                    for (int index = first; index < last; index++)
                    {
                        double seconds = Motorsport_Operating_State.TraversalSeconds(spacing, speedKph[index] / 3.6, speedKph[index + 1] / 3.6);
                        legs.Add(new Motorsport_Operating_State.Leg
                        {
                            Start = Utilities.RCPachTools.ModelPointToHare(crv.PointAt(parameters[index])),
                            End = Utilities.RCPachTools.ModelPointToHare(crv.PointAt(parameters[index + 1])),
                            StartSeconds = time, DurationSeconds = seconds,
                            StartSpeed = speedKph[index] / 3.6, EndSpeed = speedKph[index + 1] / 3.6
                        });
                        time += seconds;
                    }
                    return legs;
                }
                var result = new TrackAnalysis();

                // 1 sample per meter (you can relax this if you want)
                double L = Utilities.RCPachTools.ModelToMeters(crv.GetLength());
                int n = Math.Max(200, (int)Math.Round(L)); // at least 200 points

                double[] t = new double[n];
                double[] kappa = new double[n];
                double[] v = new double[n]; // kph

                for (int i = 0; i < n; i++)
                {
                    double s = (L * i) / (n - 1);
                    if (!crv.LengthParameter(Utilities.RCPachTools.MetersToModel(s), out double ti))
                        ti = crv.Domain.ParameterAt((double)i / (n - 1));

                    t[i] = ti;

                    var kvec = crv.CurvatureAt(ti);
                    kappa[i] = kvec.Length / Utilities.RCPachTools.ModelToMetersScale;

                    if (kappa[i] > 1e-9)
                    {
                        double R = 1.0 / kappa[i];
                        double vmax_ms = Math.Sqrt(Math.Max(0.0, lateralG * GRAVITY * R));
                        double vmax_kph = vmax_ms * 3.6;
                        v[i] = Math.Max(minSpeedKph, Math.Min(maxSpeedKph, vmax_kph));
                    }
                    else v[i] = maxSpeedKph;
                }

                double ds = L / (n - 1);

                // Rest endpoints are opt-in; the legacy FHWA solver retains its initial caps.
                if (operatingMode && launchFromRest) v[0] = 0;
                if (operatingMode && stopAtEnd) v[n - 1] = 0;

                // accel pass (forward)
                for (int i = 1; i < n; i++)
                    v[i] = Math.Min(v[i], MaxNextSpeedKph(v[i - 1], ds, accelG));

                // brake pass (backward)
                for (int i = n - 2; i >= 0; i--)
                    v[i] = Math.Min(v[i], MaxNextSpeedKph(v[i + 1], ds, brakeG));

                // segmentation thresholds
                const double MIN_SEG_LEN = 5.0;
                const double SPEED_DKPH = 10.0;
                const double DKAPPA = 0.005;

                int start = 0;
                double startS = 0.0;

                for (int i = 1; i < n; i++)
                {
                    double curS = (L * i) / (n - 1);
                    double segLen = curS - startS;

                    bool speedChanged = Math.Abs(v[i] - v[start]) > SPEED_DKPH;
                    bool curvChanged = Math.Abs(kappa[i] - kappa[start]) > DKAPPA;
                    bool last = (i == n - 1);

                    if ((segLen >= MIN_SEG_LEN && (speedChanged || curvChanged)) || last)
                    {
                        double sumV = 0.0;
                        double maxK = 0.0;
                        int count = i - start + 1;

                        for (int j = start; j <= i; j++)
                        {
                            sumV += v[j];
                            maxK = Math.Max(maxK, kappa[j]);
                        }
                        double avgV = sumV / count;

                        bool accelerating = (start == 0) || (avgV > v[Math.Max(0, start - 1)] + 1.0);
                        bool fullThrottle = accelerating && maxK < 0.01;

                        // segment end parameter: use t[i], start parameter t[start]
                        double segStartT = t[start];
                        double segEndT = t[i];

                        // approximate segment length by s difference
                        double endS = curS;

                        result.Segments.Add(new TrackSegment
                        {
                            StartT = segStartT,
                            EndT = segEndT,
                            Length = Math.Max(0.01, endS - startS),
                            AverageSpeedKph = avgV,
                            FullThrottle = fullThrottle,
                            OperatingLegs = operatingMode ? BuildOperatingLegs(t, v, start, i, ds) : null,
                            SuggestedState = operatingMode ? (v[i] < v[start] - 0.5 ? "Braking" :
                                v[i] > v[start] + 0.5 || avgV >= maxSpeedKph - 0.5 ? "Powered" : "PartLoad") : null
                        });

                        start = i;
                        startS = curS;
                    }
                }

                return result;
            }

            private static double MaxNextSpeedKph(double vPrevKph, double ds_m, double gLong)
            {
                double a = Math.Max(0.0, gLong) * GRAVITY; // m/s^2
                double vPrev = Math.Max(0.0, vPrevKph / 3.6); // m/s
                double vNext = Math.Sqrt(Math.Max(0.0, vPrev * vPrev + 2.0 * a * ds_m));
                return vNext * 3.6;
            }
        }

        [System.Runtime.InteropServices.Guid("C3DADB6E-0B9D-4F6A-ABA2-B926F1D13518")]
        public class Pach_Toggle_SrcInfo : Command
        {
            public override string EnglishName => "Pach_Toggle_SrcInfo";

            protected override Result RunCommand(RhinoDoc doc, RunMode mode)
            {
                var conduit = SourceConduit.Instance;
                conduit.ShowSourceInfo = !conduit.ShowSourceInfo;
                doc.Views.Redraw();
                RhinoApp.WriteLine(conduit.ShowSourceInfo ? "Source captions shown." : "Source captions hidden.");
                return Result.Success;
            }
        }

        /// <summary>
        /// Handles the source objects, and displays an icon instead of the point object it is based on.
        /// </summary>
        public class SourceConduit : Rhino.Display.DisplayConduit
        {
            internal bool ShowSourceInfo { get; set; } = true;

            private bool m_bHandlerAdded = false;
            private List<System.Guid> m_id_list = new List<System.Guid>();
            public List<Balloon> m_Balloons = new List<Balloon>();
            private List<RhinoCabinetDisplay> m_Cabinets = new List<RhinoCabinetDisplay>();
            private string m_last_selected_array_preview = ""; 
            private bool m_array_preview_pending = false;
            private readonly Dictionary<string, List<Guid>> m_copied_arrays = new Dictionary<string, List<Guid>>();
            private RhinoDoc m_copy_document;
            private bool? m_copy_transform;
            public Dodec d = new Dodec(0.18);
            DisplayBitmap SS;
            DisplayBitmap SU;
            DisplayBitmap LS;
            DisplayBitmap LU;

            // ROYGBIV color scale for FIA track segments (30-400 kph range)
            private static readonly Pach_Graphics.HSV_colorscale SpeedColorScale =
                new Pach_Graphics.HSV_colorscale(1, 1, 0, 4.0 / 3.0, 1, 0, 1, 1, false, 12);

            public SourceConduit()
            : base()
            {
                System.Drawing.Bitmap SSbmp = Pachyderm_Acoustic.Properties.Resources.Source_Selected;
                SSbmp.MakeTransparent(System.Drawing.Color.Black);
                System.Drawing.Bitmap SUbmp = Pachyderm_Acoustic.Properties.Resources.Source;
                SUbmp.MakeTransparent(System.Drawing.Color.Black);
                System.Drawing.Bitmap LSbmp = Pachyderm_Acoustic.Properties.Resources.LoudSpeaker_Selected;
                SSbmp.MakeTransparent(System.Drawing.Color.Black);
                System.Drawing.Bitmap LUbmp = Pachyderm_Acoustic.Properties.Resources.LoudSpeaker;
                SSbmp.MakeTransparent(System.Drawing.Color.Black);

                SS = new DisplayBitmap(SSbmp);
                SU = new DisplayBitmap(SUbmp);
                LS = new DisplayBitmap(LSbmp);
                LU = new DisplayBitmap(LUbmp);

                Instance = this;
            }

            ///<summary>The only instance of this command.</summary>
            public static SourceConduit Instance
            {
                get;
                private set;
            }
            /// <summary>
            /// Sets up watchers, which trigger events in the handling of the source objects.
            /// </summary>
            /// <param name="bAdd"></param>
            private void SetupEventHandlers(bool bAdd)
            {
                if ((bAdd))
                {
                    if ((!m_bHandlerAdded))
                    {
                        Rhino.RhinoDoc.AddRhinoObject += OnCopyObject;
                        Rhino.RhinoDoc.BeforeTransformObjects += OnBeforeTransformObjects;
                        Rhino.RhinoDoc.AfterTransformObjects += OnAfterTransformObjects;
                        Rhino.Commands.Command.EndCommand += OnEndCommand;
                        Rhino.RhinoDoc.DeleteRhinoObject += OnDeleteObject;
                        Rhino.RhinoDoc.ReplaceRhinoObject += OnReplaceObject;
                        Rhino.RhinoDoc.BeginOpenDocument += ClearConduit;
                        Rhino.RhinoDoc.NewDocument += ClearConduit;
                    }
                }
                else
                {
                    Rhino.RhinoDoc.AddRhinoObject -= OnCopyObject;
                    Rhino.RhinoDoc.BeforeTransformObjects -= OnBeforeTransformObjects;
                    Rhino.RhinoDoc.AfterTransformObjects -= OnAfterTransformObjects;
                    Rhino.Commands.Command.EndCommand -= OnEndCommand;
                    Rhino.RhinoDoc.DeleteRhinoObject -= OnDeleteObject;
                    Rhino.RhinoDoc.ReplaceRhinoObject -= OnReplaceObject;
                    Rhino.RhinoDoc.BeginOpenDocument -= ClearConduit;
                    Rhino.RhinoDoc.NewDocument -= ClearConduit;
                }

                m_bHandlerAdded = bAdd;
            }

            private bool m_bReplaceCalled = false;

            private void ClearConduit(object sender, EventArgs e)
            {
                m_copied_arrays.Clear();
                m_copy_document = null;
                m_copy_transform = null;
                Rhino.RhinoApp.Idle -= UpdateArrayPreview;
                m_array_preview_pending = false;
                if (!string.IsNullOrWhiteSpace(m_last_selected_array_preview)) SpeakerPatternConduit.Instance.Clear();
                m_last_selected_array_preview = "";
                m_id_list.Clear();
                m_Balloons.Clear();
                m_Cabinets.Clear();
                this.Enabled = false;
                // we don't want to watch for events any more 
                SetupEventHandlers(false);
            }

            private void OnReplaceObject(object sender, Rhino.DocObjects.RhinoReplaceObjectEventArgs e)
            {
                m_bReplaceCalled = true;

                try
                {
                    string typ = "";
                    typ = e.OldRhinoObject.Geometry.GetUserString("SourceType");
                    if (typ != "2" && typ != "3") return;

                    for (int i = 0; i < m_id_list.Count; i++)
                    {
                        if ((m_id_list[i] != System.Guid.Empty && e.NewRhinoObject != null))
                        {
                            if ((e.NewRhinoObject.Id == m_id_list[i]))
                            {
                                Rhino.Geometry.BoundingBox bbox = e.NewRhinoObject.Geometry.GetBoundingBox(true);
                                Update_Position(i, new Rhino.Geometry.Point3d(bbox.Min.X, bbox.Min.Y, bbox.Min.Z));
                            }
                        }
                    }
                }
                catch (Exception x)
                {
                    Rhino.RhinoApp.WriteLine(x.Message);
                }
            }

            /// <summary>
            /// What to do if an object is copied...
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="rhObject"></param>
            private void OnCopyObject(object sender, Rhino.DocObjects.RhinoObjectEventArgs e)
            {
                RhinoObject obj = e.TheObject;
                if (obj.Attributes.Name != "Acoustical Source") return;
                RhinoDoc doc = obj.Document;
                string group = obj.Geometry.GetUserString("ArrayGroup");
                if (doc != null && !doc.IsOpening && !doc.UndoActive && !doc.RedoActive && m_copy_transform != false &&
                    !m_id_list.Contains(obj.Id) && !string.IsNullOrWhiteSpace(group) &&
                    m_id_list.Any(id => doc.Objects.FindId(id)?.Geometry.GetUserString("ArrayGroup") == group))
                {
                    if (!m_copied_arrays.ContainsKey(group)) m_copied_arrays[group] = new List<Guid>();
                    m_copied_arrays[group].Add(obj.Id);
                    m_copy_document = doc;
                }
                SetSource(obj);
            }

            private void OnBeforeTransformObjects(object sender, RhinoTransformObjectsEventArgs e)
            {
                m_copy_transform = e.ObjectsWillBeCopied;
            }

            private void OnAfterTransformObjects(object sender, RhinoAfterTransformObjectsEventArgs e)
            {
                // Each completed transform in Copy/Array is a separate instance.
                FinishArrayCopies();
                m_copy_transform = null;
            }

            private void OnEndCommand(object sender, CommandEventArgs e)
            {
                // Also handles clipboard paste, which need not raise a transform event.
                FinishArrayCopies();
                m_copy_transform = null;
            }

            private void FinishArrayCopies()
            {
                RhinoDoc doc = m_copy_document;
                var copies = m_copied_arrays.ToArray();
                m_copied_arrays.Clear();
                m_copy_document = null;
                if (doc == null || doc.IsOpening || doc.UndoActive || doc.RedoActive) return;
                foreach (var copy in copies)
                {
                    List<RhinoObject> elements = copy.Value.Select(id => doc.Objects.FindId(id)).Where(obj => obj != null && obj.Geometry.GetUserString("ArrayGroup") == copy.Key).ToList();
                    if (elements.Count == 0) continue;
                    Guid group = Guid.NewGuid();
                    string label = ArraySourceConstruction.NextArrayLabel(doc);
                    HashSet<int> oldGroups = new HashSet<int>(elements.SelectMany(obj => obj.Attributes.GetGroupList() ?? new int[0])
                        .Where(index => doc.Groups.GroupMembers(index)?.All(member => member.Geometry.GetUserString("ArrayGroup") == copy.Key) == true));
                    foreach (RhinoObject element in elements)
                    {
                        int index;
                        int.TryParse(element.Geometry.GetUserString("ArrayElementIndex"), out index);
                        string device = element.Geometry.GetUserString("ArrayDeviceType") ?? "Line";
                        string control = element.Geometry.GetUserString("ArrayControlMode");
                        ArraySourceConstruction.AssignArrayMetadata(element, group, label, index, device);
                        if (!string.IsNullOrWhiteSpace(control)) element.Geometry.SetUserString("ArrayControlMode", control);
                        foreach (int oldGroup in oldGroups) element.Attributes.RemoveFromGroup(oldGroup);
                        element.CommitChanges();
                    }
                    string name = "Pachyderm " + (elements[0].Geometry.GetUserString("ArrayDeviceType") == "Column" ? "Column" : "Steerable") + " Array " + label;
                    ArraySourceConstruction.AddRhinoGroup(doc, name, elements.Select(obj => obj.Id).ToList());
                }
            }

            /// <summary>
            /// What to do if an object is deleted...
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="rhObject"></param>
            private void OnDeleteObject(object sender, Rhino.DocObjects.RhinoObjectEventArgs e)
            {
                // skip this if a replace was called beforehand 
                if ((m_bReplaceCalled))
                {
                    m_bReplaceCalled = false;
                    return;
                }

                foreach (System.Guid m_id in m_id_list)
                {
                    if ((m_id != System.Guid.Empty && e != null))
                    {
                        if ((e.TheObject.Attributes.ObjectId == m_id))
                        {
                            int index = m_id_list.IndexOf(m_id);
                            m_id_list.RemoveAt(index);
                            m_Balloons.RemoveAt(index);
                            m_Cabinets.RemoveAt(index);
                            if (m_id_list.Count < 1)
                            {
                                this.Enabled = false;
                                // we don't want to watch for events any more 
                                SetupEventHandlers(false);
                            }
                            break;
                        }
                    }
                }
            }

            /// <summary>
            /// Adds a source to the conduit.
            /// </summary>
            /// <param name="rhino_object"></param>
            public void SetSource(Rhino.DocObjects.RhinoObject rhino_object)
            {
                if ((rhino_object == null))
                {
                    if (m_id_list.Count == 0)
                    {
                        SetupEventHandlers(false);
                        Enabled = false;
                        return;
                    }
                }

                SetupEventHandlers(true);
                Enabled = true;

                if (!m_id_list.Contains(rhino_object.Attributes.ObjectId))
                {
                    m_id_list.Add(rhino_object.Attributes.ObjectId);
                    m_Cabinets.Add(BuildRhinoCabinetDisplay(rhino_object)); 
                    string typ = "";
                    typ = rhino_object.Geometry.GetUserString("SourceType");
                    if (rhino_object.ObjectType == Rhino.DocObjects.ObjectType.Point)
                    {
                        string[] strballoon = null;
                        if (typ == "2" || typ == "3")
                        {
                            strballoon = Utilities.AcousticalMath.ThirdOctaveCenters().Select(f =>
                                rhino_object.Geometry.GetUserString("BalloonThird" + f.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToArray();
                            if (!strballoon.Any(c => !string.IsNullOrWhiteSpace(c)))
                                strballoon = Utilities.AcousticalMath.OctaveCenters().Select(f =>
                                    rhino_object.Geometry.GetUserString("Balloon" + Math.Ceiling(f).ToString(System.Globalization.CultureInfo.InvariantCulture))).ToArray();
                        }
                        if (typ == "2")
                        {
                            string Aim = "";
                            string ft = "";
                            string SWLMax = "";
                            Aim = rhino_object.Geometry.GetUserString("Aiming");
                            SWLMax = strballoon.Length == 24 ? rhino_object.Geometry.GetUserString("SWLMaxThird") : rhino_object.Geometry.GetUserString("SWLMax");
                            string[] A = Aim.Split(';');
                            ft = rhino_object.Geometry.GetUserString("FileType");
                            Speaker_Balloon L = new Speaker_Balloon(strballoon, SWLMax, int.Parse(ft), Utilities.RCPachTools.ModelPointToHare(rhino_object.Geometry.GetBoundingBox(true).Min));
                            L.CurrentAlt = float.Parse(A[0]);
                            L.CurrentAzi = float.Parse(A[1]);
                            L.CurrentAxi = float.Parse(A[2]);
                            L.Update_Position();
                            this.m_Balloons.Add(L);
                        }
                        else if (typ == "3")
                        {
                            string Aim = "";
                            string SWLMax = "";
                            Aim = rhino_object.Geometry.GetUserString("Aiming");
                            SWLMax = strballoon.Length == 24 ? rhino_object.Geometry.GetUserString("SWLMaxThird") : rhino_object.Geometry.GetUserString("SWLMax");
                            string[] A = Aim.Split(';');
                            var center = Utilities.RCPachTools.ModelPointToHare(rhino_object.Geometry.GetBoundingBox(true).Min);
                            int displayBand = strballoon.Length == 24 ? 13 : 4;
                            string design = rhino_object.Geometry.GetUserString("LoudspeakerDesign");
                            if (!string.IsNullOrEmpty(design))
                            {
                                try
                                {
                                    var definition = System.Xml.Linq.XElement.Parse(design);
                                    var culture = System.Globalization.CultureInfo.InvariantCulture;
                                    if (double.TryParse((string)definition.Attribute("highestHz"),
                                        System.Globalization.NumberStyles.Float, culture, out double highest))
                                    {
                                        double[] centers = strballoon.Length == 24
                                            ? Utilities.AcousticalMath.ThirdOctaveCenters()
                                            : Utilities.AcousticalMath.OctaveCenters();
                                        int lastSolved = Array.FindLastIndex(centers, frequency => frequency <= highest);
                                        if (lastSolved >= 0) displayBand = lastSolved;
                                    }
                                }
                                catch (System.Xml.XmlException) { /* Keep the standard preview for malformed metadata. */ }
                            }
                            Balloon L = new Balloon(strballoon, center, displayBand);
                            L.CurrentAlt = float.Parse(A[0]);
                            L.CurrentAzi = float.Parse(A[1]);
                            L.CurrentAxi = float.Parse(A[2]);
                            L.Update_Position();
                            this.m_Balloons.Add(L);
                        }
                        else
                        {
                            m_Balloons.Add(null);
                        }
                    }
                    else if (rhino_object.ObjectType == Rhino.DocObjects.ObjectType.Curve)
                    {
                        m_Balloons.Add(null);
                    }
                    else if (rhino_object.ObjectType == Rhino.DocObjects.ObjectType.Brep)
                    {
                        m_Balloons.Add(null);
                    }
                }
            }

            private Dictionary<string, List<RhinoObject>> SelectedSteerableArrays(bool selectedOnly = true)
            {
                Dictionary<string, List<RhinoObject>> arrays = new Dictionary<string, List<RhinoObject>>();
                HashSet<string> selectedGroups = new HashSet<string>();

                for (int i = 0; i < m_id_list.Count; i++)
                {
                    RhinoObject obj = RhinoDoc.ActiveDoc.Objects.FindId(m_id_list[i]);
                    if (obj == null || obj.Geometry == null) continue;
                    string mode = obj.Geometry.GetUserString("SourceType");
                    string group = obj.Geometry.GetUserString("ArrayGroup");
                    if (string.IsNullOrWhiteSpace(group)) group = obj.Geometry.GetUserString("Cluster");
                    if (mode != "2" && mode != "3") continue;
                    if (string.IsNullOrWhiteSpace(group)) continue;
                    if (obj.IsSelected(false) != 0) selectedGroups.Add(group);

                    if (!arrays.ContainsKey(group))
                    {
                        arrays[group] = new List<RhinoObject>();
                    }

                    arrays[group].Add(obj);
                }

                if (selectedOnly) foreach (string group in arrays.Keys.Where(group => !selectedGroups.Contains(group)).ToArray()) arrays.Remove(group);

                if (selectedOnly) foreach (KeyValuePair<string, List<RhinoObject>> kvp in arrays)
                {
                    kvp.Value.Sort((a, b) =>
                    {
                        int ai = 0;
                        int bi = 0;

                        int.TryParse(a.Geometry.GetUserString("ArrayElementIndex"), out ai);
                        int.TryParse(b.Geometry.GetUserString("ArrayElementIndex"), out bi);

                        return ai.CompareTo(bi);
                    });
                }

                return arrays;
            }

            private void UpdateArrayPreview(object sender, EventArgs e)
            {
                Rhino.RhinoApp.Idle -= UpdateArrayPreview;
                m_array_preview_pending = false;
                if (!Enabled || RhinoDoc.ActiveDoc == null) return;
                Dictionary<string, List<RhinoObject>> selected_arrays = SelectedSteerableArrays();

                if (selected_arrays.Count > 0)
                {
                    KeyValuePair<string, List<RhinoObject>> first = selected_arrays.First();

                    if (SpeakerPatternConduit.Instance != null)
                    {
                        SpeakerPatternConduit.Instance.Mode = SpeakerPatternConduit.Display_Mode.Boundary_Contours;
                        SpeakerPatternConduit.Instance.SetArrayElements(first.Value, ArraySimulationSettings.ReferenceDistance(first.Value[0]));
                        SpeakerPatternConduit.Instance.Enabled = true;
                    }

                    m_last_selected_array_preview = first.Key;
                }
                else if (!string.IsNullOrWhiteSpace(m_last_selected_array_preview))
                {
                    if (SpeakerPatternConduit.Instance != null)
                    {
                        SpeakerPatternConduit.Instance.Clear();
                    }

                    m_last_selected_array_preview = "";
                }
            }

            protected override void DrawForeground(DrawEventArgs e)
            {
                Dictionary<string, List<RhinoObject>> arrays = SelectedSteerableArrays(false);
                Dictionary<string, List<RhinoObject>> selected_arrays = arrays.Where(array => array.Value.Any(obj => obj.IsSelected(false) != 0)).ToDictionary(array => array.Key, array => array.Value);
                HashSet<string> selected_array_groups = new HashSet<string>(selected_arrays.Keys);
                if ((selected_arrays.Count > 0 || !string.IsNullOrWhiteSpace(m_last_selected_array_preview)) && !m_array_preview_pending)
                {
                    m_array_preview_pending = true;
                    Rhino.RhinoApp.Idle += UpdateArrayPreview;
                }

                int index = 0;
                foreach (Guid G in m_id_list)
                {
                    Rhino.DocObjects.RhinoObject rhobj = Rhino.RhinoDoc.ActiveDoc.Objects.Find(G);
                    if (rhobj == null)
                    {
                        m_id_list.Remove(G);
                        m_Balloons.RemoveAt(index);
                        continue;
                    }

                    if (rhobj.Attributes.ObjectId == G)
                    {
                        if (rhobj.ObjectType == Rhino.DocObjects.ObjectType.Point)
                        {
                            string mode = rhobj.Geometry.GetUserString("SourceType");
                            // Draw our own representation of the object 
                            //m_pChannelAttrs.m_bDrawObject = false;
                            Rhino.Geometry.Point3d pt = rhobj.Geometry.GetBoundingBox(true).Min;
                            // this is a point object so the bounding box will be wee sized 
                            Rhino.Geometry.Point2d screen_pt = e.Display.Viewport.WorldToClient(pt);

                            string array_group = rhobj.Geometry.GetUserString("ArrayGroup");
                            if (string.IsNullOrWhiteSpace(array_group)) array_group = rhobj.Geometry.GetUserString("Cluster");

                            bool suppress_element_balloon = !string.IsNullOrWhiteSpace(array_group) && selected_array_groups.Contains(array_group);
                            bool array_label = !string.IsNullOrWhiteSpace(rhobj.Geometry.GetUserString("ArrayGroup")) && !string.IsNullOrWhiteSpace(rhobj.Geometry.GetUserString("ArrayGroupLabel"));
                            
                            if ((mode == "2" || mode == "3") && m_Balloons[index] != null)
                            {
                                if ((rhobj.IsSelected(false) != 0))
                                {
                                    //Display the balloon for 1khz.
                                    //e.Display.DrawSprite(LS, pt, 0.25f, true);// screen_pt, 32.0f);
                                    DrawCabinetOrSprite(e, rhobj, index, LS, pt, 0.25f);
                                    if (!suppress_element_balloon) e.Display.DrawMeshWires(Utilities.RCPachTools.HareMeshToModel(this.m_Balloons[index].m_DisplayMesh, false), Color.Blue);
                                    if (ShowSourceInfo && !array_label) e.Display.Draw2dText(index.ToString(), Color.Yellow, new Rhino.Geometry.Point2d((int)screen_pt.X, (int)screen_pt.Y + 40), false, 18, "Arial");
                                    double Theta = (m_Balloons[index].CurrentAlt + 270) * System.Math.PI / 180;
                                    double Phi = (m_Balloons[index].CurrentAzi - 90) * System.Math.PI / 180;
                                    Hare.Geometry.Vector Direction = new Hare.Geometry.Vector(Math.Sin(Theta) * Math.Cos(Phi), Math.Sin(Theta) * Math.Sin(Phi), Math.Cos(Theta));
                                    e.Display.DrawLine(pt, new Rhino.Geometry.Point3d(Direction.dx * 1000, Direction.dy * 1000, Direction.dz * 1000) + pt, Color.Red, 1);
                                }
                                else
                                {
                                    DrawCabinetOrSprite(e, rhobj, index, LU, pt, 0.25f);
                                    if (ShowSourceInfo && !array_label) e.Display.Draw2dText(index.ToString(), Color.Black, new Rhino.Geometry.Point2d((int)screen_pt.X, (int)screen_pt.Y + 40), false, 18, "Arial");
                                }
                            }
                            else
                            {
                                if ((rhobj.IsSelected(false) != 0))
                                {
                                    e.Display.DrawLines(d.GetLines(pt), Color.Yellow);
                                    List<Circle> circles = d.GetCircles(pt);
                                    foreach (Circle c in circles)
                                    {
                                        e.Display.DrawCircle(c, Color.Red);
                                        Circle c1 = c;
                                        c1.Radius += 0.02;
                                        e.Display.DrawCircle(c1, Color.Red);
                                        c1.Radius -= 0.04;
                                        e.Display.DrawCircle(c1, Color.Red);
                                    }
                                    //e.Display.DrawSprite(SS, pt, 0.5f, true);// screen_pt, 32.0f);
                                    if (ShowSourceInfo) e.Display.Draw2dText(index.ToString(), Color.Yellow, new Rhino.Geometry.Point2d((int)screen_pt.X, (int)screen_pt.Y + 40), false, 12, "Arial");
                                }
                                else
                                {
                                    e.Display.DrawLines(d.GetLines(pt), Color.Black);
                                    List<Circle> circles = d.GetCircles(pt);
                                    foreach (Circle c in circles)
                                    {
                                        e.Display.DrawCircle(c, Color.Red);
                                        Circle c1 = c;
                                        c1.Radius += 0.02;
                                        e.Display.DrawCircle(c1, Color.Red);
                                        c1.Radius -= 0.04;
                                        e.Display.DrawCircle(c1, Color.Red);
                                    }
                                    //e.Display.DrawSprite(SU, pt, 0.5f, true);// screen_pt, 32.0f, Color.Black);
                                    if (ShowSourceInfo) e.Display.Draw2dText(index.ToString(), Color.Black, new Rhino.Geometry.Point2d((int)screen_pt.X, (int)screen_pt.Y + 40), false, 12, "Arial");
                                }
                            }
                        }
                        else if (rhobj.ObjectType == Rhino.DocObjects.ObjectType.Brep)
                        {
                            Rhino.Geometry.Point3d pt = (rhobj.Geometry as Rhino.Geometry.Brep).GetBoundingBox(false).Center;
                            Rhino.Geometry.Point2d screen_pt = e.Display.Viewport.WorldToClient(pt);
                            if ((rhobj.IsSelected(false) != 0))
                            {
                                e.Display.DrawSprite(SS, pt, 0.5f, true);// screen_pt, 32.0f);
                                if (ShowSourceInfo) e.Display.Draw2dText(index.ToString(), Color.Yellow, new Rhino.Geometry.Point2d((int)screen_pt.X, (int)screen_pt.Y + 40), false, 12, "Arial");
                            }
                            else
                            {
                                e.Display.DrawSprite(SU, pt, 0.5f, true);// screen_pt, 32.0f, Color.Black);
                                if (ShowSourceInfo) e.Display.Draw2dText(index.ToString(), Color.Black, new Rhino.Geometry.Point2d((int)screen_pt.X, (int)screen_pt.Y + 40), false, 12, "Arial");
                            }
                        }
                        else if (rhobj.ObjectType == Rhino.DocObjects.ObjectType.Curve)
                        {
                            Rhino.Geometry.Curve crv = (rhobj.Geometry as Rhino.Geometry.Curve);
                            Rhino.Geometry.Point3d[] pts;
                            double[] par = crv.DivideByLength(10, true, out pts);
                            if (par == null || par.Length == 0) par = crv.DivideByCount(2, true, out pts);

                            // Check if this is an FIA track segment or any clustered line source
                            string sourceType = rhobj.Geometry.GetUserString("SourceType");
                            string segmentSpeedStr = rhobj.Geometry.GetUserString("SegmentSpeed");
                            string fullThrottleStr = rhobj.Geometry.GetUserString("FullThrottle");
                            string clusterStr = rhobj.Geometry.GetUserString("Cluster");
                            bool isFiaSegment = sourceType == "FIA_Track_Segment" && !string.IsNullOrEmpty(segmentSpeedStr);
                            bool isClusteredLine = !string.IsNullOrEmpty(clusterStr);
                            bool suppressEndpointLabels = isFiaSegment || isClusteredLine;

                            Color segmentColor = Color.Red;
                            bool fullThrottle = false;

                            if (isFiaSegment)
                            {
                                double speed = double.Parse(segmentSpeedStr);
                                fullThrottle = fullThrottleStr == "True";
                                Eto.Drawing.Color etoColor = SpeedColorScale.GetValue(speed, 30, 400);
                                segmentColor = Color.FromArgb(etoColor.ToArgb());
                            }

                            // Line thickness: thicker for full throttle segments
                            int lineThickness = fullThrottle ? 3 : 1;

                            // Draw circles along the curve
                            for (int i = 0; i < par.Length; i++)
                            {
                                Rhino.Geometry.Vector3d V = crv.TangentAt(par[i]);
                                Plane circlePlane = new Rhino.Geometry.Plane(pts[i], V);

                                e.Display.DrawCircle(new Circle(circlePlane, .5), segmentColor, lineThickness);
                                e.Display.DrawCircle(new Circle(circlePlane, .7), segmentColor, lineThickness);
                                e.Display.DrawCircle(new Circle(circlePlane, 1.2), segmentColor, lineThickness);
                                e.Display.DrawCircle(new Circle(circlePlane, 1.4), segmentColor, lineThickness);
                                e.Display.DrawCircle(new Circle(circlePlane, 1.9), segmentColor, lineThickness);
                                e.Display.DrawCircle(new Circle(circlePlane, 2.1), segmentColor, lineThickness);
                            }

                            // Draw direction arrow at midpoint
                            double midParam = crv.Domain.Mid;
                            Point3d midPt = crv.PointAt(midParam);
                            Vector3d tangent = crv.TangentAt(midParam);
                            tangent.Unitize();

                            double arrowLength = 3.0;
                            double arrowHeadSize = 1.5;
                            Point3d arrowTip = midPt + tangent * arrowLength;
                            Vector3d perp = Vector3d.CrossProduct(tangent, Vector3d.ZAxis);
                            if (perp.Length < 0.01) perp = Vector3d.CrossProduct(tangent, Vector3d.XAxis);
                            perp.Unitize();

                            Point3d arrowLeft = arrowTip - tangent * arrowHeadSize + perp * arrowHeadSize * 0.5;
                            Point3d arrowRight = arrowTip - tangent * arrowHeadSize - perp * arrowHeadSize * 0.5;

                            int arrowThickness = fullThrottle ? 4 : 2;
                            e.Display.DrawLine(midPt, arrowTip, segmentColor, arrowThickness);
                            e.Display.DrawLine(arrowTip, arrowLeft, segmentColor, arrowThickness);
                            e.Display.DrawLine(arrowTip, arrowRight, segmentColor, arrowThickness);

                            // Midpoint speed label (only for FIA segments)
                            if (ShowSourceInfo && isFiaSegment)
                            {
                                Point2d screenMid = e.Display.Viewport.WorldToClient(midPt);
                                string speedLabel = $"{segmentSpeedStr} km/h";
                                if (fullThrottle) speedLabel += " [WOT]";

                                Color textColor = (rhobj.IsSelected(false) != 0) ? Color.Yellow : Color.White;
                                e.Display.Draw2dText(speedLabel, textColor, new Point2d((int)screenMid.X, (int)screenMid.Y - 20), true, 16, "Arial");
                            }

                            if (ShowSourceInfo && !suppressEndpointLabels)
                            {
                                Rhino.Geometry.Point2d screen_pt0 = e.Display.Viewport.WorldToClient(pts[0]);
                                Rhino.Geometry.Point2d screen_pt1 = e.Display.Viewport.WorldToClient(pts[pts.Length - 1]);
                                if ((rhobj.IsSelected(false) != 0))
                                {
                                    e.Display.Draw2dText(index.ToString(), Color.Yellow, new Rhino.Geometry.Point2d((int)screen_pt0.X, (int)screen_pt0.Y + 40), false, 12, "Arial");
                                    e.Display.Draw2dText(index.ToString(), Color.Yellow, new Rhino.Geometry.Point2d((int)screen_pt1.X, (int)screen_pt1.Y + 40), false, 12, "Arial");
                                }
                                else
                                {
                                    e.Display.Draw2dText(index.ToString(), Color.Black, new Rhino.Geometry.Point2d((int)screen_pt0.X, (int)screen_pt0.Y + 40), false, 12, "Arial");
                                    e.Display.Draw2dText(index.ToString(), Color.Black, new Rhino.Geometry.Point2d((int)screen_pt1.X, (int)screen_pt1.Y + 40), false, 12, "Arial");
                                }
                            }
                        }
                    }
                    index++;
                }
                if (!ShowSourceInfo) return;

                foreach (var array in arrays)
                {
                    string label = array.Value[0].Geometry.GetUserString("ArrayGroupLabel");
                    if (string.IsNullOrWhiteSpace(label)) continue;
                    BoundingBox bounds = BoundingBox.Unset;
                    foreach (RhinoObject element in array.Value) bounds.Union(element.Geometry.GetBoundingBox(true));
                    Point2d center = e.Display.Viewport.WorldToClient(bounds.Center);
                    e.Display.Draw2dText(label, selected_array_groups.Contains(array.Key) ? Color.Yellow : Color.Black, new Point2d(center.X, center.Y + 40), false, 18, "Arial");
                }
            }

            public void AddBalloon(System.Guid ID, Balloon B)
            {
                for (int i = 0; i < m_id_list.Count; i++)
                {
                    if ((ID == m_id_list[i]))
                    {
                        if (m_Balloons == null) m_Balloons = new List<Balloon>();
                        if (m_Balloons.Count < m_id_list.Count)
                        {
                            while (m_Balloons.Count < m_id_list.Count) m_Balloons.Add(null);
                        }

                        if (m_Cabinets == null) m_Cabinets = new List<RhinoCabinetDisplay>();
                        if (m_Cabinets.Count < m_id_list.Count)
                        {
                            while (m_Cabinets.Count < m_id_list.Count) m_Cabinets.Add(null);
                        }

                        m_Balloons[i] = B;

                        Rhino.DocObjects.RhinoObject rhobj = null;
                        if (Rhino.RhinoDoc.ActiveDoc != null)
                        {
                            rhobj = Rhino.RhinoDoc.ActiveDoc.Objects.Find(ID);
                        }

                        m_Cabinets[i] = rhobj != null ? BuildRhinoCabinetDisplay(rhobj) : null;

                        return;
                    }
                }
            }

            private void DrawCabinetOrSprite(DrawEventArgs e, Rhino.DocObjects.RhinoObject rhobj, int index, DisplayBitmap fallbackSprite, Rhino.Geometry.Point3d pt, float spriteScale)
            {
                RhinoCabinetDisplay cab = GetCabinetDisplay(rhobj, index);

                if (cab != null && cab.HasGeometry)
                {
                    DrawCabinet(e, cab);
                    return;
                }

                if (rhobj.Geometry.GetUserString("ArrayMode") == "Steerable" &&
                    !string.IsNullOrWhiteSpace(rhobj.Geometry.GetUserString("ArrayGroup"))) return;

                e.Display.DrawSprite(fallbackSprite, pt, spriteScale, true);
            }

            private RhinoCabinetDisplay GetCabinetDisplay(Rhino.DocObjects.RhinoObject rhobj, int index)
            {
                while (m_Cabinets.Count < m_id_list.Count) m_Cabinets.Add(null);

                int hash = GetCabinetHash(rhobj);
                RhinoCabinetDisplay cab = m_Cabinets[index];

                if (cab == null || cab.Hash != hash)
                {
                    cab = BuildRhinoCabinetDisplay(rhobj);
                    m_Cabinets[index] = cab;
                }

                return cab;
            }

            private void DrawCabinet(DrawEventArgs e, RhinoCabinetDisplay cab)
            {
                Color wireColor = Color.Black;
                Color bodyColor = Color.FromArgb(110, 110, 110);

                if (cab.Mesh != null && cab.Mesh.Vertices.Count > 0 && cab.Mesh.Faces.Count > 0)
                {
                    DisplayMaterial material = new DisplayMaterial(bodyColor, 0.35);
                    e.Display.DrawMeshShaded(cab.Mesh, material);
                    e.Display.DrawMeshWires(cab.Mesh, wireColor);
                }

                for (int i = 0; i < cab.Lines.Count; i++)
                {
                    e.Display.DrawLine(cab.Lines[i], wireColor, 1);
                }
            }

            private RhinoCabinetDisplay BuildRhinoCabinetDisplay(Rhino.DocObjects.RhinoObject rhobj)
            {
                if (rhobj == null || rhobj.Geometry == null) return null;

                string pointNotation = rhobj.Geometry.GetUserString("CLF_CabinetPoints");
                string faceNotation = rhobj.Geometry.GetUserString("CLF_CabinetFaces");
                string lineNotation = rhobj.Geometry.GetUserString("CLF_CabinetLines");

                Hare.Geometry.Point origin = GetHareSourceOrigin(rhobj);

                double alt;
                double azi;
                double axial;

                Cabinet_Geometry_Parser.ParseAiming( rhobj.Geometry.GetUserString("Aiming"), out alt, out azi, out axial);

                double unitScale = 1.0 / Utilities.RCPachTools.GetModelToMetersScale(rhobj.Document ?? Rhino.RhinoDoc.ActiveDoc);

                Cabinet_Geometry cab = Cabinet_Geometry_Parser.ParseAndTransform( pointNotation, faceNotation, lineNotation, origin, alt, azi, axial, unitScale);

                if (cab == null || !cab.HasGeometry) return null;

                RhinoCabinetDisplay display = new RhinoCabinetDisplay();

                if (cab.HasMesh)
                {
                    display.Mesh = BuildRhinoCabinetMesh(cab);
                }

                if (cab.HasLines)
                {
                    for (int i = 0; i < cab.Lines.Count; i++)
                    {
                        Cabinet_Line line = cab.Lines[i];

                        display.Lines.Add(new Rhino.Geometry.Line(
                            new Rhino.Geometry.Point3d(line.A.x, line.A.y, line.A.z),
                            new Rhino.Geometry.Point3d(line.B.x, line.B.y, line.B.z)));
                    }
                }

                display.Hash = GetCabinetHash(rhobj);

                return display.HasGeometry ? display : null;
            }

            // Cabinet placement uses document coordinates even though the parser accepts a Hare point.
            private Hare.Geometry.Point GetHareSourceOrigin(Rhino.DocObjects.RhinoObject rhobj)
            {
                Rhino.Geometry.Point pt = rhobj.Geometry as Rhino.Geometry.Point;

                if (pt != null)
                {
                    Rhino.Geometry.Point3d p = pt.Location;
                    return new Hare.Geometry.Point(p.X, p.Y, p.Z);
                }

                Rhino.Geometry.BoundingBox bbox = rhobj.Geometry.GetBoundingBox(true);
                return new Hare.Geometry.Point(bbox.Min.X, bbox.Min.Y, bbox.Min.Z);
            }

            // Preserve caller units: unplaced templates are meters; placed cabinets are document geometry.
            internal static Rhino.Geometry.Mesh BuildRhinoCabinetMesh(Cabinet_Geometry cab)
            {
                Rhino.Geometry.Mesh mesh = new Rhino.Geometry.Mesh();

                for (int i = 0; i < cab.Vertices.Count; i++)
                {
                    Hare.Geometry.Point p = cab.Vertices[i];
                    mesh.Vertices.Add(p.x, p.y, p.z);
                }

                for (int i = 0; i < cab.Faces.Count; i++)
                {
                    int[] face = cab.Faces[i];

                    if (face == null || face.Length < 3) continue;

                    if (face.Length == 3)
                    {
                        mesh.Faces.AddFace(face[0], face[1], face[2]);
                    }
                    else if (face.Length == 4)
                    {
                        mesh.Faces.AddFace(face[0], face[1], face[2], face[3]);
                    }
                    else
                    {
                        for (int j = 1; j < face.Length - 1; j++)
                        {
                            mesh.Faces.AddFace(face[0], face[j], face[j + 1]);
                        }
                    }
                }

                if (mesh.Faces.Count == 0) return null;

                mesh.Normals.ComputeNormals();
                mesh.Compact();

                return mesh;
            }

            private int GetCabinetHash(Rhino.DocObjects.RhinoObject rhobj)
            {
                unchecked
                {
                    int hash = 17;

                    hash = hash * 23 + (rhobj.Geometry.GetUserString("CLF_CabinetPoints") ?? "").GetHashCode();
                    hash = hash * 23 + (rhobj.Geometry.GetUserString("CLF_CabinetFaces") ?? "").GetHashCode();
                    hash = hash * 23 + (rhobj.Geometry.GetUserString("CLF_CabinetLines") ?? "").GetHashCode();
                    hash = hash * 23 + (rhobj.Geometry.GetUserString("Aiming") ?? "").GetHashCode();

                    Rhino.Geometry.BoundingBox bbox = rhobj.Geometry.GetBoundingBox(true);
                    hash = hash * 23 + bbox.Min.GetHashCode();

                    return hash;
                }
            }

            /// <summary>
            /// The ids of the receiver point objects. Rhino objects all have GUIDs.
            /// </summary>
            public List<System.Guid> UUID
            {
                get
                {
                    return m_id_list;
                }
            }

            /// <summary>
            /// Call when balloons or sources have key changes.
            /// </summary>
            public void Update_Position(int ID, Rhino.Geometry.Point3d P)
            {
                if (m_Balloons[ID] == null) return;
                m_Balloons[ID].Update_Position(Utilities.RCPachTools.ModelPointToHare(P));
            }

            public double[] SWL(int idx)
            {
                string Pow = Rhino.RhinoDoc.ActiveDoc.Objects.Find(UUID[idx]).Geometry.GetUserString("SWL");
                string[] power = Pow.Split(';');
                double[] powerLevels = new double[8];
                powerLevels[0] = double.Parse(power[0]);
                powerLevels[1] = double.Parse(power[1]);
                powerLevels[2] = double.Parse(power[2]);
                powerLevels[3] = double.Parse(power[3]);
                powerLevels[4] = double.Parse(power[4]);
                powerLevels[5] = double.Parse(power[5]);
                powerLevels[6] = double.Parse(power[6]);
                powerLevels[7] = double.Parse(power[7]);
                return powerLevels;
            }

            public void Update_Aiming(System.Guid id, float alt, float azi, float axi)
            {
                for (int i = 0; i < m_id_list.Count; i++)
                {
                    if (m_Balloons == null) return;
                    if ((id == m_id_list[i]))
                    {
                        if (m_Balloons[i] == null) return;
                        m_Balloons[i].CurrentAlt = alt;
                        m_Balloons[i].CurrentAzi = azi;
                        m_Balloons[i].CurrentAxi = axi;
                        m_Balloons[i].Update_Position();
                    }
                }
            }

            private sealed class RhinoCabinetDisplay
            {
                public Rhino.Geometry.Mesh Mesh;
                public readonly List<Rhino.Geometry.Line> Lines = new List<Rhino.Geometry.Line>();
                public int Hash;

                public bool HasGeometry
                {
                    get
                    {
                        return (Mesh != null && Mesh.Vertices.Count > 0 && Mesh.Faces.Count > 0)
                            || Lines.Count > 0;
                    }
                }
            }
            public class Dodec
            {
                List<Rhino.Geometry.Line> L = new List<Rhino.Geometry.Line>();
                Vector3d[] C = new Vector3d[12];
                double r;

                public Dodec(double radius)
                {
                    r = radius;
                    double phi = (Math.Sqrt(5) - 1) / 2;
                    double a = r / Math.Sqrt(3);
                    double b = a / phi;
                    double c = a * phi;
                    int[] sign = new int[2] { -1, 1 };

                    L.Add(new Line(c, 0, b, -c, 0, b));//0
                    L.Add(new Line(c, 0, -b, -c, 0, -b));//1
                    L.Add(new Line(L[0].From, new Point3d(a, a, a)));//2
                    L.Add(new Line(L[0].From, new Point3d(a, -a, a)));//3
                    L.Add(new Line(L[0].To, new Point3d(-a, a, a)));//4
                    L.Add(new Line(L[0].To, new Point3d(-a, -a, a)));//5
                    L.Add(new Line(L[1].From, new Point3d(a, a, -a)));//6
                    L.Add(new Line(L[1].From, new Point3d(a, -a, -a)));//7
                    L.Add(new Line(L[1].To, new Point3d(-a, a, -a)));//8
                    L.Add(new Line(L[1].To, new Point3d(-a, -a, -a)));//9
                    L.Add(new Line(L[2].To, new Point3d(0, b, c)));//10
                    L.Add(new Line(L[4].To, new Point3d(0, b, c)));//11
                    L.Add(new Line(L[3].To, new Point3d(0, -b, c)));//12
                    L.Add(new Line(L[5].To, new Point3d(0, -b, c)));//13
                    L.Add(new Line(L[6].To, new Point3d(0, b, -c)));//14
                    L.Add(new Line(L[8].To, new Point3d(0, b, -c)));//15
                    L.Add(new Line(L[7].To, new Point3d(0, -b, -c)));//16
                    L.Add(new Line(L[9].To, new Point3d(0, -b, -c)));//17
                    L.Add(new Line(L[10].To, L[14].To));//18
                    L.Add(new Line(L[12].To, L[16].To));//19
                    Point3d Ppp = new Point3d(b, c, 0);
                    Point3d Ppm = new Point3d(b, -c, 0);
                    Point3d Pmp = new Point3d(-b, c, 0);
                    Point3d Pmm = new Point3d(-b, -c, 0);
                    L.Add(new Line(L[2].To, Ppp));//20
                    L.Add(new Line(L[6].To, Ppp));//21
                    L.Add(new Line(L[3].To, Ppm));//22
                    L.Add(new Line(L[7].To, Ppm));//23
                    L.Add(new Line(L[21].To, L[22].To));//24
                    L.Add(new Line(L[4].To, Pmp));//25
                    L.Add(new Line(L[8].To, Pmp));//26
                    L.Add(new Line(L[5].To, Pmm));//27
                    L.Add(new Line(L[9].To, Pmm));//28
                    L.Add(new Line(L[26].To, L[28].To));//29

                    r *= 0.7;
                    C[0] = new Vector3d(-r, 0, -r * phi);
                    C[1] = new Vector3d(-r, 0, r * phi);
                    C[2] = new Vector3d(r, 0, -r * phi);
                    C[3] = new Vector3d(r, 0, r * phi);
                    C[4] = new Vector3d(-r * phi, -r, 0);
                    C[5] = new Vector3d(-r * phi, r, 0);
                    C[6] = new Vector3d(r * phi, -r, 0);
                    C[7] = new Vector3d(r * phi, r, 0);
                    C[8] = new Vector3d(0, -r * phi, -r);
                    C[9] = new Vector3d(0, r * phi, -r);
                    C[10] = new Vector3d(0, -r * phi, r);
                    C[11] = new Vector3d(0, r * phi, r);
                }

                public List<Line> GetLines(Point3d p)
                {
                    List<Line> OUTPUT = new List<Line>();

                    foreach (Line l in L)
                    {
                        OUTPUT.Add(new Line(l.From + p, l.To + p));
                    }

                    return OUTPUT;
                }

                public List<Circle> GetCircles(Point3d p)
                {
                    List<Circle> OUTPUT = new List<Circle>();

                    foreach (Vector3d c in C)
                    {
                        OUTPUT.Add(new Circle(new Plane(c + p, c), .3 * r));
                    }

                    return OUTPUT;
                }
            }
        }
    }
}
