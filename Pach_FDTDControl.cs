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

using Eto.Forms;
using Hare.Geometry;
using Pachyderm_Acoustic.Audio;
using Pachyderm_Acoustic.Environment;
using Pachyderm_Acoustic.Utilities;
using Rhino.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using FvmModel = Pachyderm_Acoustic.Numeric.TimeDomain.Acoustic_Compact_FDTD_RC;
using FvmGridType = Pachyderm_Acoustic.Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType;
using FvmMicrophone = Pachyderm_Acoustic.Numeric.TimeDomain.Microphone_Compact;
using FvmSignal = Pachyderm_Acoustic.Numeric.TimeDomain.Signal_Driver_Compact;
using System.Threading.Tasks;

namespace Pachyderm_Acoustic
{
    namespace UI
    {
        [GuidAttribute("7c62fae6-efa7-4c07-af12-cd440049c7fc")]
        public class PachTDNumericControl : Panel, IPanel
        {
            Color_Output_Control scatcolorlayout;
            private Label Freq_Feedback;
            internal Eto.Forms.Button Forw;
            private Eto.Forms.TabControl TabsPrime;
            private Eto.Forms.TabPage EigenTab;
            private Eto.Forms.TabPage ScatTab;
            private Eto.Forms.CheckBox EdgeFreq;
            internal Eto.Forms.Button Preview;
            private Eto.Forms.GroupBox TimeContainer;
            private Eto.Forms.Label Time_Preview;
            internal Eto.Forms.Button PlayContinuous;
            internal Eto.Forms.Button ForwVis;
            internal Eto.Forms.ComboBox Color_Selection;
            private Eto.Forms.NumericStepper Pos_Select;
            internal Eto.Forms.ComboBox AxisSelect;
            private Eto.Forms.ListBox Map_Planes;
            private Eto.Forms.Button AddPlane;
            internal Eto.Forms.NumericStepper Frequency_Selection;
            internal Eto.Forms.NumericStepper Freq_Max;
            internal Eto.Forms.DropDown SourceSelect;
            private Eto.Forms.DropDown Eigen_Extent;
            private Eto.Forms.Button CalculateSim;
            internal Eto.Forms.DropDown Receiver_Choice;
            internal Eto.Forms.NumericStepper CO_TIME;
            private Eto.Forms.Button Export_Signal;
            private ScottPlot.Eto.EtoPlot Frequency_View;
            private ScottPlot.Eto.EtoPlot TransientView;
            private readonly DropDown ResponseBand = new DropDown { Enabled = false };
            private readonly CheckBox LockUserScale = new CheckBox { Text = "Lock User Scale", Checked = false, Enabled = false };
            private readonly double[] responseCenters = AcousticalMath.ThirdOctaveCenters();
            private static readonly double thirdOctaveEdge = Math.Pow(2, 1.0 / 6);
            private Eto.Forms.ListBox EigenFrequencies;
            internal Eto.Forms.TextBox Folder_Status;
            private Eto.Forms.Button SetFolder;
            private readonly MovieCapture movie = new MovieCapture();
            private readonly NumericStepper frameRate = new NumericStepper
            {
                MinValue = 1,
                MaxValue = 120,
                Value = 30,
                DecimalPlaces = 0,
                Increment = 1,
                Width = 70
            };
            private Eto.Forms.TabPage VisTab;
            private Eto.Forms.Button CalculateScattering;
            private Eto.Forms.Button ScatExport;
            private ScottPlot.Eto.EtoPlot ScatteringGraph;
            private Eto.Forms.DropDown Analysis_Technique;
            private Eto.Forms.NumericStepper ScatteringRadius;
            private Eto.Forms.NumericStepper Sample_Depth;
            private Eto.Forms.DropDown ScatLimit;
            private Eto.Forms.Slider Freq_Trackbar1;
            private Eto.Forms.Slider Freq_Trackbar2;
            internal Eto.Forms.DropDown Scat_Param_Select;
            private Eto.Forms.GroupBox DirBox;
            private Eto.Forms.CheckBox Scat_Dir_75;
            private Eto.Forms.CheckBox Scat_Dir_60;
            private Eto.Forms.CheckBox Scat_Dir_45;
            private Eto.Forms.CheckBox Scat_Dir_30;
            private Eto.Forms.CheckBox Scat_Dir_15;
            private Eto.Forms.CheckBox Scat_Dir_00;
            private Eto.Forms.TabPage InsertionTab;
            private Eto.Forms.NumericStepper IL_ChamberLength;
            private Eto.Forms.NumericStepper IL_ChamberWidth;
            private Eto.Forms.NumericStepper IL_ChamberHeight;
            private Eto.Forms.NumericStepper IL_ApertureWidth;
            private Eto.Forms.NumericStepper IL_ApertureHeight;
            private Eto.Forms.NumericStepper IL_Time;
            private Eto.Forms.DropDown IL_Limit;
            private Eto.Forms.DropDown IL_Param_Select;
            private Eto.Forms.Button CalculateInsertion;
            private Eto.Forms.ListBox InsertionBandResults;
            private ScottPlot.Eto.EtoPlot InsertionGraph;
            private Eto.Forms.CheckBox GroundPlane;
            private Eto.Forms.Button DeletePlane;
            private Eto.Forms.CheckBox EigenPML;
            private Eto.Forms.CheckBox VisualPML;
            private Medium_Properties_Group Medium;
            private Color_Output_Control viscolor;
            private Eto.Forms.TextBox SourceSWL_Input;
            private Eto.Forms.Button CalcBandLoss;
            private Eto.Forms.ListBox BandLossResults;

            double[] IL_Frequency;
            double[] IL_Direct;
            double[] IL_Normalized;

            public PachTDNumericControl()
            {
                Instance = this;

                this.Forw = new Eto.Forms.Button();
                this.TabsPrime = new Eto.Forms.TabControl();
                this.EigenTab = new Eto.Forms.TabPage();
                this.Export_Signal = new Eto.Forms.Button();
                this.CO_TIME = new Eto.Forms.NumericStepper();
                this.CalculateSim = new Eto.Forms.Button();
                this.Eigen_Extent = new Eto.Forms.ComboBox();
                this.EigenFrequencies = new Eto.Forms.ListBox { Height = 180 };
                this.Receiver_Choice = new Eto.Forms.ComboBox();
                this.EigenPML = new Eto.Forms.CheckBox();
                this.VisTab = new Eto.Forms.TabPage();
                this.DirBox = new Eto.Forms.GroupBox();
                this.Scat_Dir_75 = new Eto.Forms.CheckBox();
                this.Scat_Dir_60 = new Eto.Forms.CheckBox();
                this.Scat_Dir_45 = new Eto.Forms.CheckBox();
                this.Scat_Dir_30 = new Eto.Forms.CheckBox();
                this.Scat_Dir_15 = new Eto.Forms.CheckBox();
                this.Scat_Dir_00 = new Eto.Forms.CheckBox();
                this.ScatExport = new Eto.Forms.Button();
                this.ScatLimit = new Eto.Forms.DropDown();
                this.Analysis_Technique = new Eto.Forms.DropDown();
                this.Sample_Depth = new Eto.Forms.NumericStepper();
                this.ScatteringRadius = new Eto.Forms.NumericStepper();
                this.Freq_Trackbar1 = new Eto.Forms.Slider();
                this.Freq_Trackbar2 = new Eto.Forms.Slider();
                this.Scat_Param_Select = new Eto.Forms.DropDown();
                this.CalculateScattering = new Eto.Forms.Button();
                this.ScatTab = new Eto.Forms.TabPage();
                this.InsertionTab = new Eto.Forms.TabPage();
                this.IL_ChamberLength = new Eto.Forms.NumericStepper();
                this.IL_ChamberWidth = new Eto.Forms.NumericStepper();
                this.IL_ChamberHeight = new Eto.Forms.NumericStepper();
                this.IL_ApertureWidth = new Eto.Forms.NumericStepper();
                this.IL_ApertureHeight = new Eto.Forms.NumericStepper();
                this.IL_Time = new Eto.Forms.NumericStepper();
                this.IL_Limit = new Eto.Forms.DropDown();
                this.IL_Param_Select = new Eto.Forms.DropDown();
                this.CalculateInsertion = new Eto.Forms.Button();
                this.InsertionBandResults = new Eto.Forms.ListBox();
                this.EdgeFreq = new Eto.Forms.CheckBox();
                this.Freq_Max = new Eto.Forms.NumericStepper();
                this.Frequency_Selection = new Eto.Forms.NumericStepper();
                this.SourceSelect = new Eto.Forms.ComboBox();
                this.Preview = new Eto.Forms.Button();
                this.TimeContainer = new Eto.Forms.GroupBox();
                this.Time_Preview = new Eto.Forms.Label();
                this.PlayContinuous = new Eto.Forms.Button();
                this.ForwVis = new Eto.Forms.Button();
                this.AxisSelect = new Eto.Forms.ComboBox();
                this.Map_Planes = new Eto.Forms.ListBox();
                this.AddPlane = new Eto.Forms.Button();
                this.SetFolder = new Eto.Forms.Button();
                this.Folder_Status = new Eto.Forms.TextBox();
                this.GroundPlane = new Eto.Forms.CheckBox();
                this.Pos_Select = new Eto.Forms.NumericStepper();
                this.DeletePlane = new Eto.Forms.Button();
                this.VisualPML = new Eto.Forms.CheckBox();

                ////Eigen values interface
                this.TabsPrime.Pages.Add(this.EigenTab);
                this.EigenTab.Text = "Eigen Values";

                DynamicLayout DLE1 = new DynamicLayout();
                Label label2 = new Label();
                label2.Text = "Calculate up to:";
                this.Eigen_Extent.Items.Add("63 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("125 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("250 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("500 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("1000 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("2000 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("4000 Hz. Octave Band");
                this.Eigen_Extent.Items.Add("8000 Hz. Octave Band");
                Label Explbl1 = new Label();
                Explbl1.Text = "Experimental";
                Explbl1.BackgroundColor = Eto.Drawing.Colors.Red;
                Explbl1.TextColor = Eto.Drawing.Colors.White;
                DLE1.AddRow(label2, this.Eigen_Extent, Explbl1);

                DynamicLayout DLE2 = new DynamicLayout();
                Label label5 = new Label();
                label5.Text = "Cutoff Time (ms):";
                this.CO_TIME.MaxValue = 8000;
                this.CO_TIME.MinValue = 100;
                this.CO_TIME.Value = 1000;
                this.EigenPML.Checked = false;
                this.EigenPML.Text = "PML";
                DLE2.AddRow(label5, null, CO_TIME, EigenPML);

                this.CalculateSim.Text = "Calculate";
                this.CalculateSim.Click += this.CalculateSim_Click;

                DynamicLayout DLE4 = new DynamicLayout();
                Label label20 = new Label();
                label20.Text = "Receiver";
                this.Receiver_Choice.SelectedIndex = 0;
                this.Receiver_Choice.SelectedIndexChanged += this.Receiver_Choice_SelectedIndexChanged;
                this.Export_Signal.Text = "Export...";
                this.Export_Signal.Click += this.Export_Signal_Click;
                DLE4.AddRow(label20, null, Receiver_Choice, Export_Signal);

                ResponseBand.Items.Add("Broadband");
                ResponseBand.SelectedIndex = 0;
                ResponseBand.SelectedIndexChanged += Update_Graph;
                LockUserScale.CheckedChanged += Update_Graph;
                DLE4.AddRow(new Label { Text = "Third-Octave Filter" }, ResponseBand, LockUserScale);

                // 
                // Frequency_View
                // 
                Frequency_View = new ScottPlot.Eto.EtoPlot();
                Frequency_View.Size = new Eto.Drawing.Size(-1, 200);
                Frequency_View.Plot.Title("Frequency Domain Response", 10);
                Frequency_View.Plot.XLabel("Frequency (Hertz)", 10);
                Frequency_View.Plot.YLabel("Sound Pressure Level (dB)", 10);
                // 
                // TransientView
                // 
                TransientView = new ScottPlot.Eto.EtoPlot();
                TransientView.Size = new Eto.Drawing.Size(-1, 200);
                TransientView.Plot.Title("Time Domain Response", 10);
                TransientView.Plot.XLabel("Time (seconds)", 10);
                TransientView.Plot.YLabel("Sound Pressure Level (dB)", 10);

                DynamicLayout DLE7 = new DynamicLayout();
                Label label6 = new Label();
                label6.Text = "Eigen-Frequencies";
                label6.TextAlignment = TextAlignment.Center;
                label6.Width = 150;
                this.EigenFrequencies.SelectedIndexChanged += this.EigenFrequencies_SelectedIndexChanged;
                DLE7.AddRow(label6, EigenFrequencies);

                DynamicLayout EigenLayout = new DynamicLayout();
                EigenLayout.Spacing = new Eto.Drawing.Size(8, 8);
                DLE1.Spacing = new Eto.Drawing.Size(8, 8);
                EigenLayout.AddRow(DLE1);
                DLE2.Spacing = new Eto.Drawing.Size(8, 8);
                EigenLayout.AddRow(DLE2);
                EigenLayout.AddRow(CalculateSim);
                DLE4.Spacing = new Eto.Drawing.Size(8, 8);
                EigenLayout.AddRow(DLE4);
                EigenLayout.AddRow(TransientView);
                EigenLayout.AddRow(Frequency_View);
                DLE7.Spacing = new Eto.Drawing.Size(8, 8);
                EigenLayout.AddRow(DLE7);
                EigenLayout.AddRow(BandLossResults);

                EigenTab.Content = new Scrollable { Border = BorderType.None, Content = EigenLayout };

                ////Scattering Tab
                this.TabsPrime.Pages.Add(this.ScatTab);
                this.TabsPrime.MouseUp += this.Lab_Focus;
                this.ScatTab.Text = "Scattering Analysis";
                this.DirBox.Text = "Direction";

                this.Scat_Dir_00.Checked = true;
                this.Scat_Dir_00.Text = "Normal Incidence";
                this.Scat_Dir_15.Text = "15 Degrees";
                this.Scat_Dir_30.Text = "30 Degrees";
                this.Scat_Dir_45.Text = "45 Degrees";
                this.Scat_Dir_60.Text = "60 Degrees";
                this.Scat_Dir_75.Text = "75 Degrees";
                DirBox.Width = 125;
                StackLayout dirlyt = new StackLayout();
                dirlyt.Items.Add(Scat_Dir_00);
                dirlyt.Items.Add(Scat_Dir_15);
                dirlyt.Items.Add(Scat_Dir_30);
                dirlyt.Items.Add(Scat_Dir_45);
                dirlyt.Items.Add(Scat_Dir_60);
                dirlyt.Items.Add(Scat_Dir_75);
                dirlyt.Spacing = 5;
                DirBox.Content = dirlyt;

                DynamicLayout SCtrls = new DynamicLayout();
                SCtrls.Spacing = new Eto.Drawing.Size(8, 8);
                Label Explbl2 = new Label();
                Explbl2.Text = "Experimental";
                Explbl2.TextColor = Eto.Drawing.Colors.Red;
                //Explbl2.TextColor = Eto.Drawing.Colors.White;

                SCtrls.AddRow(Explbl2);

                Label label9 = new Label();
                label9.Text = "Analysis Type:";
                Analysis_Technique.Width = 200;
                this.Analysis_Technique.Items.Add("Correlation Scattering Coefficient (FVM)");
                //this.Analysis_Technique.Items.Add("Correlation Scattering Coefficient (BEM)");
                this.Analysis_Technique.SelectedIndexChanged += this.LabGuideParametersChanged;
                SCtrls.AddRow(label9, null, Analysis_Technique);

                Label label12 = new Label();
                label12.Text = "Calculate up to:";
                this.ScatLimit.Items.Add("63 Hz. Octave Band");
                this.ScatLimit.Items.Add("125 Hz. Octave Band");
                this.ScatLimit.Items.Add("250 Hz. Octave Band");
                this.ScatLimit.Items.Add("500 Hz. Octave Band");
                this.ScatLimit.Items.Add("1000 Hz. Octave Band");
                this.ScatLimit.Items.Add("2000 Hz. Octave Band");
                this.ScatLimit.Items.Add("4000 Hz. Octave Band");
                this.ScatLimit.Items.Add("8000 Hz. Octave Band");
                this.ScatLimit.SelectedIndex = 3;
                ScatLimit.Width = 200;
                SCtrls.AddRow(label12, null, ScatLimit);

                Label label11 = new Label();
                label11.Text = "Depth of Sample (meters)";
                Sample_Depth.Width = 200;
                this.Sample_Depth.DecimalPlaces = 2;
                this.Sample_Depth.Value = 0;
                this.Sample_Depth.ValueChanged += this.LabGuideParametersChanged;
                SCtrls.AddRow(label11, null, Sample_Depth);

                Label label7 = new Label();
                label7.Text = "Measurement Radius (meters)";
                ScatteringRadius.Width = 200;
                this.ScatteringRadius.DecimalPlaces = 1;
                this.ScatteringRadius.Value = 1;
                this.ScatteringRadius.ValueChanged += this.LabGuideParametersChanged;
                SCtrls.AddRow(label7, null, ScatteringRadius);

                DynamicLayout top = new DynamicLayout();
                top.AddRow(SCtrls, DirBox);

                DynamicLayout ScatLyt = new DynamicLayout();
                ScatLyt.AddRow(top);

                DynamicLayout calclyt = new DynamicLayout();
                this.CalculateScattering.Text = "Calculate";
                CalculateScattering.Width = 250;
                this.CalculateScattering.Click += this.CalculateScattering_Click;
                this.ScatExport.Text = "Export...";
                this.ScatExport.Click += this.Export_Scat_Click;
                calclyt.Spacing = new Eto.Drawing.Size(8, 8);
                calclyt.AddRow(CalculateScattering, null, ScatExport);
                ScatLyt.AddRow(calclyt);
                ScatteringGraph = new ScottPlot.Eto.EtoPlot();
                ScatteringGraph.Size = new Eto.Drawing.Size(-1, 200);
                ScatteringGraph.Plot.Title("Scattering Performance", 10);
                ScatteringGraph.Plot.XLabel("Frequency (Hz.)", 10);
                ScatteringGraph.Plot.YLabel("Scattering Coefficient", 10);

                ScatLyt.AddRow(ScatteringGraph);

                DynamicLayout FreqCtrl = new DynamicLayout();

                Label label18 = new Label();
                label18.Text = "Parameter Selection";

                this.Scat_Param_Select.Items.Add("Total Reflected Power");
                this.Scat_Param_Select.Items.Add("Correlation Coefficient");
                this.Scat_Param_Select.SelectedIndex = 0;
                this.Scat_Param_Select.SelectedIndexChanged += this.Scat_Output_Changed;

                Freq_Feedback = new Label();
                this.Freq_Feedback.Text = "Frequency Selection: 0 to 8000 Hz.";

                this.Freq_Trackbar1.Value = 1;
                this.Freq_Trackbar1.MouseUp += this.Freq_Trackbar_Scroll;

                this.Freq_Trackbar2.MaxValue = 4095;
                this.Freq_Trackbar2.MouseUp += this.Freq_Trackbar_Scroll;
                FreqCtrl.AddRow(label18);
                FreqCtrl.AddRow(Scat_Param_Select);
                FreqCtrl.AddRow(Freq_Feedback);
                FreqCtrl.AddRow(Freq_Trackbar1);
                FreqCtrl.AddRow(Freq_Trackbar2);
                FreqCtrl.Spacing = new Eto.Drawing.Size(8, 8);

                scatcolorlayout = new Color_Output_Control(FreqCtrl);
                scatcolorlayout.setscale(-30, 0);

                scatcolorlayout.On_Output_Changed += Scat_Output_Changed;
                scatcolorlayout.Update += Scat_Output_Changed;

                ScatLyt.AddRow(scatcolorlayout);
                ScatLyt.Spacing = new Eto.Drawing.Size(8, 8);
                ScatTab.Content = ScatLyt;

                ////Insertion Loss Tab
                this.TabsPrime.Pages.Add(this.InsertionTab);
                this.InsertionTab.Text = "Insertion Loss";

                DynamicLayout ILCtrls = new DynamicLayout();
                ILCtrls.Spacing = new Eto.Drawing.Size(8, 8);

                Label ILWarning = new Label();
                ILWarning.Text = "Geometric insertion loss (FVM). Material-based through-transmission is not implemented.";
                ILWarning.TextColor = Eto.Drawing.Colors.Red;
                ILCtrls.AddRow(ILWarning);

                Label il1 = new Label();
                il1.Text = "Chamber Length - each side (meters)";
                IL_ChamberLength.DecimalPlaces = 2;
                IL_ChamberLength.MinValue = 0.5;
                IL_ChamberLength.MaxValue = 50;
                IL_ChamberLength.Value = 3.5;
                IL_ChamberLength.ValueChanged += InsertionGuideParametersChanged;
                ILCtrls.AddRow(il1, null, IL_ChamberLength);

                Label il2 = new Label();
                il2.Text = "Chamber Width (meters)";
                IL_ChamberWidth.DecimalPlaces = 2;
                IL_ChamberWidth.MinValue = 0.5;
                IL_ChamberWidth.MaxValue = 50;
                IL_ChamberWidth.Value = 3.0;
                IL_ChamberWidth.ValueChanged += InsertionGuideParametersChanged;
                ILCtrls.AddRow(il2, null, IL_ChamberWidth);

                Label il3 = new Label();
                il3.Text = "Chamber Height (meters)";
                IL_ChamberHeight.DecimalPlaces = 2;
                IL_ChamberHeight.MinValue = 0.5;
                IL_ChamberHeight.MaxValue = 50;
                IL_ChamberHeight.Value = 2.5;
                IL_ChamberHeight.ValueChanged += InsertionGuideParametersChanged;
                ILCtrls.AddRow(il3, null, IL_ChamberHeight);

                Label il4 = new Label();
                il4.Text = "Aperture Width (meters)";
                IL_ApertureWidth.DecimalPlaces = 2;
                IL_ApertureWidth.MinValue = 0.1;
                IL_ApertureWidth.MaxValue = 20;
                IL_ApertureWidth.Value = 1.2;
                IL_ApertureWidth.ValueChanged += InsertionGuideParametersChanged;
                ILCtrls.AddRow(il4, null, IL_ApertureWidth);

                Label il5 = new Label();
                il5.Text = "Aperture Height (meters)";
                IL_ApertureHeight.DecimalPlaces = 2;
                IL_ApertureHeight.MinValue = 0.1;
                IL_ApertureHeight.MaxValue = 20;
                IL_ApertureHeight.Value = 1.2;
                IL_ApertureHeight.ValueChanged += InsertionGuideParametersChanged;
                ILCtrls.AddRow(il5, null, IL_ApertureHeight);

                Label il6 = new Label();
                il6.Text = "Calculation Time (ms)";
                IL_Time.MinValue = 100;
                IL_Time.MaxValue = 10000;
                IL_Time.Value = 1500;
                ILCtrls.AddRow(il6, null, IL_Time);

                Label il7 = new Label();
                il7.Text = "Calculate up to:";
                IL_Limit.Items.Add("63 Hz. Octave Band");
                IL_Limit.Items.Add("125 Hz. Octave Band");
                IL_Limit.Items.Add("250 Hz. Octave Band");
                IL_Limit.Items.Add("500 Hz. Octave Band");
                IL_Limit.Items.Add("1000 Hz. Octave Band");
                IL_Limit.Items.Add("2000 Hz. Octave Band");
                IL_Limit.Items.Add("4000 Hz. Octave Band");
                IL_Limit.Items.Add("8000 Hz. Octave Band");
                IL_Limit.SelectedIndex = 3;
                ILCtrls.AddRow(il7, null, IL_Limit);

                Label il8 = new Label();
                il8.Text = "Display";
                IL_Param_Select.Items.Add("Insertion Loss");
                IL_Param_Select.Items.Add("Normalized Transfer Loss");
                IL_Param_Select.SelectedIndex = 0;
                IL_Param_Select.SelectedIndexChanged += Insertion_Output_Changed;
                ILCtrls.AddRow(il8, null, IL_Param_Select);

                CalculateInsertion.Text = "Calculate";
                CalculateInsertion.Width = 250;
                CalculateInsertion.Click += CalculateInsertionLoss_Click;

                DynamicLayout IL_Panel = new DynamicLayout();
                IL_Panel.AddRow(ILCtrls);
                IL_Panel.AddRow(CalculateInsertion);

                InsertionGraph = new ScottPlot.Eto.EtoPlot();
                InsertionGraph.Size = new Eto.Drawing.Size(-1, 250);
                InsertionGraph.Plot.Title("Insertion Loss", 10);
                InsertionGraph.Plot.XLabel("Frequency (Hz.)", 10);
                InsertionGraph.Plot.YLabel("Insertion Loss (dB)", 10);

                InsertionBandResults.Height = 180;

                DynamicLayout ILLyt = new DynamicLayout();
                ILLyt.Spacing = new Eto.Drawing.Size(8, 8);
                ILLyt.AddRow(IL_Panel);
                ILLyt.AddRow(InsertionGraph);
                ILLyt.AddRow(InsertionBandResults);
                InsertionTab.Content = ILLyt;

                ////Visualization Tab
                this.TabsPrime.Pages.Add(this.VisTab);

                this.VisTab.Text = "Visualization";
                DynamicLayout vislyt = new DynamicLayout();
                vislyt.DefaultSpacing = new Eto.Drawing.Size(8, 8);
                DynamicLayout Ctrls = new DynamicLayout();
                Ctrls.Spacing = new Eto.Drawing.Size(8, 8);

                Label label8 = new Label();
                label8.Text = "Source Signal:";
                this.SourceSelect.Items.Add("Sine Wave", nameof(FvmSignal.Signal_Type.Sine_Tone));
                this.SourceSelect.Items.Add("Band-Limited Impulse", nameof(FvmSignal.Signal_Type.Dirac_Pulse));
                this.SourceSelect.Items.Add("Sine Pulse", nameof(FvmSignal.Signal_Type.Sine_Pulse));
                this.SourceSelect.Items.Add("Pseudo Random Noise", nameof(FvmSignal.Signal_Type.SteadyState_Noise));
                this.SourceSelect.Items.Add("Noise Spectrum", nameof(FvmSignal.Signal_Type.Spectrum));
                SourceSelect.SelectedIndex = 0;
                Label label17 = new Label();
                label17.BackgroundColor = Eto.Drawing.Colors.Red;
                label17.TextColor = Eto.Drawing.Colors.White;
                label17.Text = "Experimental";
                Ctrls.AddRow(label8, SourceSelect, label17);

                Label label10 = new Label();
                label10.Text = "Frequency Selection";
                this.Frequency_Selection.MaxValue = 100000;
                this.Frequency_Selection.MinValue = 1;
                this.Frequency_Selection.Value = 250;
                Ctrls.AddRow(label10, null, Frequency_Selection);

                Label label1 = new Label();
                label1.Text = "Frequency Max";
                this.Freq_Max.MaxValue = 10000000;
                this.Freq_Max.MinValue = Math.Floor(62.5 * Utilities.Numerics.rt2);
                this.Freq_Max.MaximumDecimalPlaces = 3;
                this.Freq_Max.Value = 250;
                Ctrls.AddRow(label1, null, Freq_Max);
                vislyt.AddRow(Ctrls);

                this.GroundPlane.Checked = false;
                this.GroundPlane.Text = "Reflective Ground Plane";
                this.VisualPML.Checked = true;
                this.VisualPML.Text = "PML";
                this.VisualPML.Checked = false;
                DynamicLayout dtls = new DynamicLayout();
                dtls.AddRow(null, VisualPML, null, GroundPlane, null);
                vislyt.AddRow(dtls);

                DynamicLayout playlyt = new DynamicLayout();
                playlyt.Spacing = new Eto.Drawing.Size(8, 8);
                PlayContinuous.Text = "Play Continuous";
                PlayContinuous.Click += Loop_Click;
                PlayContinuous.Width = 250;
                this.ForwVis.Text = ">>";
                this.ForwVis.Click += this.Forw_Click;
                this.Preview.Text = "Calculate & Run";
                this.Preview.Click += this.Calculate_Click;
                this.TimeContainer.Text = "Current Time (ms)";
                this.Time_Preview.Text = "Time_Preview";
                TimeContainer.Content = Time_Preview;

                playlyt.AddRow(TimeContainer, PlayContinuous, ForwVis);
                vislyt.AddRow(playlyt);
                vislyt.AddRow(Preview);
                vislyt.AddRow(movie.Button, new Label { Text = "Frame rate (fps)" }, frameRate);

                this.AxisSelect.Items.Add("X");
                this.AxisSelect.Items.Add("Y");
                this.AxisSelect.Items.Add("Z");
                this.AxisSelect.SelectedIndex = 2;
                this.AxisSelect.SelectedIndexChanged += this.AxisSelect_SelectedIndexChanged;
                this.Pos_Select.ValueChanged += this.Pos_Select_ValueChanged;
                this.Pos_Select.MinValue = 0;
                DynamicLayout Planes = new DynamicLayout();
                Planes.AddRow(Map_Planes);
                DynamicLayout PlaneButtons = new DynamicLayout();
                PlaneButtons.Spacing = new Eto.Drawing.Size(8, 8);
                PlaneButtons.AddRow(AxisSelect, Pos_Select);
                Planes.AddRow(PlaneButtons);

                this.AddPlane.Text = "Add Plane";
                this.AddPlane.Click += this.AddPlane_Click;
                this.DeletePlane.Text = "Delete Plane";
                this.DeletePlane.Click += this.DeletePlane_Click;
                DynamicLayout buttons = new DynamicLayout();
                buttons.AddRow(AddPlane, DeletePlane);
                Planes.AddRow(buttons);
                Planes.Spacing = new Eto.Drawing.Size(8, 8);
                viscolor = new Color_Output_Control(Planes);
                viscolor.Update += Param_Max_ValueChanged;

                vislyt.AddRow(viscolor);

                this.SetFolder.Text = "Select Output Folder";
                this.SetFolder.Click += this.SetFolder_Click;
                this.Folder_Status.ReadOnly = true;
                DynamicLayout OutFldr = new DynamicLayout();
                OutFldr.Spacing = new Eto.Drawing.Size(8, 8);
                OutFldr.AddRow(SetFolder, Folder_Status);
                movie.Button.Click += async (sender, args) =>
                {
                    if (Running) Loop_Click(null, EventArgs.Empty);
                    await playbackTask;
                    if (!movie.IsRecording && (!VisualizationPrepared || FDTD.SD.frequency != Frequency_Selection.Value || SourceSelect.SelectedKey != visualizationSignalType.ToString()) && !await PrepareVisualizationAsync(false)) return;
                    frameRate.Enabled = false;
                    try
                    {
                        await movie.ToggleAsync(frameRate.Value);
                        if (movie.IsRecording && !Running)
                        {
                            await Eto.Forms.Application.Instance.InvokeAsync(() =>
                            {
                                if (FDTD.n > 0) FDTD.reset(FDTD.SD.frequency, visualizationSignalType);
                                Time_Preview.Text = "0";
                                Show_Field();
                                StartContinuous();
                            });
                        }
                    }
                    finally
                    {
                        frameRate.Enabled = !movie.IsRecording;
                    }
                };
                vislyt.AddRow(OutFldr);

                Medium = new Medium_Properties_Group();
                vislyt.AddRow(Medium);
                VisTab.Content = vislyt;

                this.TabsPrime.SelectedIndex = 0;
                this.Content = TabsPrime;

                Analysis_Technique.SelectedIndex = 0;
                Eigen_Extent.SelectedIndex = 4;
                scale = viscolor.Scale;
                scatterscale = scatcolorlayout.Scale;
            }

            protected override void Dispose(bool disposing)
            {
                movie.Dispose();
                base.Dispose(disposing);
                FileLocation.Dispose();
                scatcolorlayout.Dispose();
                Freq_Feedback.Dispose();
                Forw.Dispose();
                EigenTab.Dispose();
                ScatTab.Dispose();
                EdgeFreq.Dispose();
                Preview.Dispose();
                frameRate.Dispose();
                TimeContainer.Dispose();
                PlayContinuous.Dispose();
                ForwVis.Dispose();
                Pos_Select.Dispose();
                AxisSelect.Dispose();
                Map_Planes.Dispose();
                AddPlane.Dispose();
                Frequency_Selection.Dispose();
                Freq_Max.Dispose();
                SourceSelect.Dispose();
                Eigen_Extent.Dispose();
                CalculateSim.Dispose();
                Receiver_Choice.Dispose();
                ResponseBand.Dispose();
                LockUserScale.Dispose();
                CO_TIME.Dispose();
                Export_Signal.Dispose();
                Frequency_View.Dispose();
                TransientView.Dispose();
                EigenFrequencies.Dispose();
                Folder_Status.Dispose();
                SetFolder.Dispose();
                CalculateScattering.Dispose();
                ScatExport.Dispose();
                ScatteringGraph.Dispose();
                Analysis_Technique.Dispose();
                ScatteringRadius.Dispose();
                Sample_Depth.Dispose();
                ScatLimit.Dispose();
                Freq_Trackbar1.Dispose();
                Freq_Trackbar2.Dispose();
                Scat_Param_Select.Dispose();
                DirBox.Dispose();
                Scat_Dir_75.Dispose();
                Scat_Dir_60.Dispose();
                Scat_Dir_45.Dispose();
                Scat_Dir_30.Dispose();
                Scat_Dir_15.Dispose();
                Scat_Dir_00.Dispose();
                InsertionTab.Dispose();
                IL_ChamberLength.Dispose();
                IL_ChamberWidth.Dispose();
                IL_ChamberHeight.Dispose();
                IL_ApertureWidth.Dispose();
                IL_ApertureHeight.Dispose();
                IL_Time.Dispose();
                IL_Limit.Dispose();
                IL_Param_Select.Dispose();
                CalculateInsertion.Dispose();
                InsertionBandResults.Dispose();
                InsertionGraph.Dispose();
                GroundPlane.Dispose();
                DeletePlane.Dispose();
                EigenPML.Dispose();
                VisualPML.Dispose();
                Medium.Dispose();
                viscolor.Dispose();
                SourceSWL_Input.Dispose();
                CalcBandLoss.Dispose();
                BandLossResults.Dispose();
                c.Enabled = false;
            }

            ///<summary>Gets the only instance of the PachydermAcoustic plug-in.</summary>
            public static PachTDNumericControl Instance
            {
                get;
                private set;
            }

            #region Visualization

            private Pach_Graphics.Colorscale scale;
            private Pach_Graphics.Colorscale scatterscale;
            public delegate void Populator(double Dist);
            public Numeric.TimeDomain.Acoustic_Compact_FDTD_RC FDTD;
            WaveConduit P;
            HemisphereConduit SP;
            Rhino.Geometry.Mesh[][] M;
            private Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type visualizationSignalType;
            private (string Room, double MaxFrequency, bool Pml, double Temperature, double Humidity,
            double Pressure, int AttenuationMethod, bool EdgeCorrection)? freefieldGridSettings;
            private bool VisualizationPrepared => FDTD != null && M != null && ReferenceEquals(M[0], FDTD.m_templateX);
            List<List<double>> Pressure;
            CellConduit c = CellConduit.Instance;

            public void Toggle_Conduits_On(object sender, System.EventArgs e)
            {
                if (P != null) P.Enabled = true;
            }
            public void Toggle_Conduits_Off(object sender, System.EventArgs e)
            {
                if (P != null) P.Enabled = false;
            }

            private async void Calculate_Click(object sender, System.EventArgs e)
            {
                await PrepareVisualizationAsync(true);
            }

            private async Task<bool> PrepareVisualizationAsync(bool startPlayback)
            {
                if (!Preview.Enabled || !CalculateSim.Enabled || movie.IsRecording) return false;
                Preview.Enabled = false;
                try
                {
                    Source[] sources = RCPachTools.GetSource(0);
                    if (sources == null || sources.Length == 0)
                    {
                        Rhino.RhinoApp.WriteLine("No source specified. Exiting calculation.");
                        return false;
                    }

                    Hare.Geometry.Point[] Rec = RCPachTools.GetReceivers().ToArray();

                    if (!Enum.TryParse(SourceSelect.SelectedKey, out FvmSignal.Signal_Type s_type))
                        s_type = FvmSignal.Signal_Type.Dirac_Pulse;

                    FvmSignal signal = new FvmSignal(s_type, Frequency_Selection.Value, 1, sources, calibrateFreefieldPower: true);
                    FvmMicrophone microphone = new FvmMicrophone(Rec);
                    FvmGridType gridType = GroundPlane.Checked == true ? FvmGridType.Terrain : FvmGridType.Freefield;
                    double maxFrequency = Freq_Max.Value;
                    // Keep the exact grid limit when the stepper displays a rounded eigen limit.
                    if (eigenResultMaxFrequency is double resultLimit &&
                        maxFrequency == Math.Round(resultLimit, Freq_Max.MaximumDecimalPlaces))
                        maxFrequency = resultLimit;

                    if (s_type == FvmSignal.Signal_Type.Sine_Tone && signal.frequency > maxFrequency)
                    {
                        Rhino.RhinoApp.WriteLine("Sine frequency must be at or below the FVM frequency maximum.");
                        return false;
                    }

                    if (!await PrepareFvmGridAsync(signal, microphone, maxFrequency, 3000, gridType, VisualPML.Checked == true))
                        return false;

                    if (P == null)
                    {
                        P = new WaveConduit(viscolor.scale, new double[] { viscolor.Min, viscolor.Max });
                        this.Load += Toggle_Conduits_On;
                        this.UnLoad += Toggle_Conduits_Off;
                    }
                    Time_Preview.Text = "0";
                    M = new Rhino.Geometry.Mesh[3][] { FDTD.m_templateX, FDTD.m_templateY, FDTD.m_templateZ };
                    visualizationSignalType = s_type;

                    P.SetColorScale(viscolor.Scale, new double[] { viscolor.Min, viscolor.Max });

                    if (AxisSelect.SelectedIndex == 0) Pos_Select.MaxValue = FDTD.xDim - 1;
                    else if (AxisSelect.SelectedIndex == 1) Pos_Select.MaxValue = FDTD.yDim - 1;
                    else if (AxisSelect.SelectedIndex == 2) Pos_Select.MaxValue = FDTD.zDim - 1;

                    if (Map_Planes.Items.Count == 0)
                    {
                        Pos_Select.Value = Pos_Select.MaxValue / 2;
                        AddPlane_Click(new object(), new EventArgs());
                    }

                    Show_Field();
                    if (startPlayback) StartContinuous();

                    return true;
                }
                finally
                {
                    Preview.Enabled = true;
                }
            }

            private double CutOffLength()
            {
                return ((double)CO_TIME.Value / 1000) * C_Sound();
            }

            private double C_Sound()
            {
                return AcousticalMath.SoundSpeed(Medium.Temp_Celsius);
            }

            private async Task LoopStart()
            {
                do
                {
                    if (Running)
                    {
                        await Task.Run(() => Forw_proc());
                        await Task.Delay(Math.Max(1, (int)(1000 / frameRate.Value)));
                    }
                    else
                    {
                        break;
                    }
                }
                while (true);
            }

            private void Forw_Click(object sender, EventArgs e)
            {
                if (VisualizationPrepared && !Running && playbackTask.IsCompleted)
                    Forw_proc();
            }

            private void Show_Field()
            {
                List<int> X = new List<int>(), Y = new List<int>(), Z = new List<int>();

                foreach (CutPlane p in PlaneList)
                {
                    if (p.axis == 0) X.Add(p.pos);
                    else if (p.axis == 1) Y.Add(p.pos);
                    else if (p.axis == 2) Z.Add(p.pos);
                }

                List<List<Hare.Geometry.Point>> hpts = new List<List<Hare.Geometry.Point>>();

                Eto.Forms.Application.Instance.Invoke(() =>
                {
                    FDTD.Pressure_Points(ref hpts, ref Pressure, X.ToArray(), Y.ToArray(), Z.ToArray(), 0.00002 * Math.Pow(10, viscolor.Min / 20), false, false, true);
                    List<List<Rhino.Geometry.Point3d>> Pts = new List<List<Rhino.Geometry.Point3d>>();

                    Rhino.Geometry.Mesh C = new Rhino.Geometry.Mesh();

                    FDTD.Sem_custom_mesh.WaitOne();
                    if (FDTD.m_templateC != null)
                    {
                        C = FDTD.m_templateC;
                        int ct = Pressure.Count;
                        Pressure.Add(new List<double>());
                        for (int i = 0; i < C.Faces.Count; i++) Pressure[ct].Add(FDTD.m_referenceC[i].P);
                    }
                    FDTD.Sem_custom_mesh.Release();


                    for (int i = 0; i < hpts.Count; i++)
                    {
                        Pts.Add(new List<Rhino.Geometry.Point3d>());
                        for (int j = 0; j < hpts[i].Count; j++)
                        {
                            Pts[i].Add(RCPachTools.HarePointToModel(hpts[i][j]));
                        }
                    }

                    P.Populate(X.ToArray(), Y.ToArray(), Z.ToArray(), C, FDTD.dx, Pressure, M);

                    Rhino.RhinoDoc.ActiveDoc.Views.Redraw();
                });
            }

            private void Forw_proc()
            {
                double t = FDTD.Increment();

                Rhino.RhinoApp.CommandPrompt = string.Format("Running {0} Hz., {1} ms.", FDTD.SD.frequency, Math.Round(t * 1000));

                Show_Field();

                Eto.Forms.Application.Instance.Invoke(() =>
                {
                    Time_Preview.Text = Math.Round(t, 3).ToString();

                    Rhino.RhinoDoc.ActiveDoc.Views.Redraw();

                    ////////////////////////
                    if (movie.IsRecording)
                        movie.Capture(Rhino.RhinoDoc.ActiveDoc.Views.ActiveView);
                    else if (Folder_Status.Text.Length > 0)
                    {
                        int j = (int)Math.Round(t / FDTD.dt);
                        string number;
                        if (j < 100)
                        {
                            if (t < 10) number = "00" + j.ToString();
                            else number = "0" + j.ToString();
                        }
                        else number = j.ToString();

                        string framePath = System.IO.Path.Combine(Folder_Status.Text, "frame" + number + ".jpg");
                        Rhino.RhinoApp.RunScript($"-ViewCaptureToFile \"{framePath}\" Width=1280 Height=720 DrawGrid=No Enter", true);
                    }
                    /////////////////////////
                });

                OnIncrement(EventArgs.Empty);
            }

            protected virtual void OnIncrement(EventArgs e)
            {
                Incremented?.Invoke(this, e);
            }

            public event EventHandler Incremented;

            bool Running = false;
            private Task playbackTask = Task.CompletedTask;

            private void Loop_Click(object sender, EventArgs e)
            {
                if (PlayContinuous.Text == "Play Continuous")
                {
                    if (VisualizationPrepared && Preview.Enabled && CalculateSim.Enabled && playbackTask.IsCompleted)
                        StartContinuous();
                }
                else
                {
                    Running = false;
                    Time_Preview.Enabled = true;
                    PlayContinuous.Text = "Play Continuous";
                }
            }

            private void StartContinuous()
            {
                Running = true;
                Time_Preview.Enabled = false;
                PlayContinuous.Text = "Pause";
                playbackTask = LoopStart();
            }

            private void Param_Max_ValueChanged(object sender, EventArgs e)
            {
                P.SetColorScale(viscolor.Scale, new double[2] { viscolor.Min, viscolor.Max });
            }

            private void Output_Click(object sender, EventArgs e)
            {
                Eto.Forms.SelectFolderDialog sf = new Eto.Forms.SelectFolderDialog();
                if (sf.ShowDialog(this) == Eto.Forms.DialogResult.Ok)
                {
                    for (int i = 0; i < FDTD.zDim; i++)
                    {
                        using var bitmap = new SkiaSharp.SKBitmap(FDTD.xDim, FDTD.yDim);
                        for (int j = 0; j < FDTD.xDim; j++)
                            for (int k = 0; k < FDTD.yDim; k++)
                            {
                                int V = (int)(255 * (20 * Math.Log10(FDTD.P(j, k, i) / 0.00002) / 200));
                                V = (V > 200) ? 200 : (V < 0) ? 0 : V;
                                bitmap.SetPixel(j, k, new SkiaSharp.SKColor((byte)V, (byte)V, (byte)V));
                            }
                        using var png = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
                        using var output = System.IO.File.Create(System.IO.Path.Combine(sf.Directory, i + ".png"));
                        png.SaveTo(output);
                    }
                }
            }

            private class CutPlane
            {
                public int pos;
                public int axis;

                public CutPlane(int Axis, int Pos)
                {
                    pos = Pos;
                    axis = Axis;
                }

                public override string ToString()
                {
                    return string.Format("{0} Axis - Pos {1}", axis == 0 ? "X" : axis == 1 ? "Y" : "Z", pos);
                }
            }

            List<CutPlane> PlaneList = new System.Collections.Generic.List<CutPlane>();

            private void AddPlane_Click(object sender, EventArgs e)
            {
                CutPlane CP = new CutPlane(AxisSelect.SelectedIndex, (int)Pos_Select.Value);
                PlaneList.Add(CP);
                Map_Planes.Items.Add(CP.ToString());
            }

            private void DeletePlane_Click(object sender, EventArgs e)
            {
                if (PlaneList == null || PlaneList.Count == 0) return;
                PlaneList.RemoveAt(Map_Planes.SelectedIndex);
                Map_Planes.Items.RemoveAt(Map_Planes.SelectedIndex);
            }

            private void AxisSelect_SelectedIndexChanged(object sender, EventArgs e)
            {
                if (Map_Planes.SelectedIndex < 0) return;
                PlaneList[Map_Planes.SelectedIndex].axis = AxisSelect.SelectedIndex;

                if (FDTD != null)
                {
                    Pos_Select.MaxValue = (PlaneList[Map_Planes.SelectedIndex].axis == 0 ? (int)(FDTD.xDim - 1) : PlaneList[Map_Planes.SelectedIndex].axis == 1 ? (int)(FDTD.yDim - 1) : (int)(FDTD.zDim - 1));
                }
            }

            private void Pos_Select_ValueChanged(object sender, EventArgs e)
            {
                if (Map_Planes.SelectedIndex < 0) return;
                PlaneList[Map_Planes.SelectedIndex].pos = (int)Pos_Select.Value;
            }

            #endregion

            #region Simulation
            double samplefrequency;
            EigenConduit Eigen_View;
            private double eigenSampleRate;
            private double? eigenResultMaxFrequency;
            private bool eigenResultPml;

            private async void CalculateSim_Click(object sender, EventArgs e)
            {
                if (Medium == null)
                {
                    MessageBox.Show("The Medium properties control is not initialized. Please close and reopen the panel.",
                        "Initialization Error", MessageBoxButtons.OK);
                    return;
                }

                if (!CalculateSim.Enabled || !Preview.Enabled || movie.IsRecording) return;

                Source[] Src = RCPachTools.GetSource(0);

                List<Hare.Geometry.Point> Rec = RCPachTools.GetReceivers();
                if (Src == null || Src.Length < 1 || Rec == null || Rec.Count < 1)
                {
                    Rhino.RhinoApp.WriteLine("Model geometry not specified... Exiting calculation...");
                    MessageBox.Show("Please ensure that:\n- A valid room model is defined\n- At least one source is placed\n- At least one receiver is placed",
                        "Missing Model Components", MessageBoxButtons.OK);
                    return;
                }

                if (Eigen_Extent.SelectedIndex < 0)
                {
                    MessageBox.Show("Please select a frequency band to calculate up to.",
                        "No Frequency Band Selected", MessageBoxButtons.OK);
                    return;
                }

                double f = 62.5 * Math.Pow(2, Eigen_Extent.SelectedIndex);
                double maxFrequency = f * Utilities.Numerics.rt2;
                bool pml = EigenPML.Checked == true;
                FvmSignal signal = new FvmSignal(FvmSignal.Signal_Type.Sinc_Function, f, 1, Src, calibrateFreefieldPower: true);
                FvmMicrophone microphone = new FvmMicrophone(Rec.ToArray());

                CalculateSim.Enabled = false;
                try
                {
                    if (!await PrepareFvmGridAsync(signal, microphone, maxFrequency, CO_TIME.Value, FvmGridType.Freefield, pml))
                        return;

                    M = null;
                    if (P != null) P.Enabled = false;
                    FDTD.RuntoCompletion();

                    microphone.reset();
                    double[][] recordings = microphone.Recordings()[0];
                    for (int i = 0; i < recordings.Length; i++)
                        recordings[i] = Pach_SP.FIR_AirAttenuation(recordings[i], (int)FDTD.SampleFrequency, 20.0, 50.0, 101.325, 0);

                    SetSims(Rec.ToArray(), recordings, FDTD.SampleFrequency, maxFrequency, pml);
                }
                finally
                {
                    CalculateSim.Enabled = true;
                }
            }

            /// <summary>Display completed receiver pressure recordings on the Rhino UI thread.</summary>
            public void SetSims(Hare.Geometry.Point[] receivers, double[][] recordings, double sampleRate)
            {
                SetSims(receivers, recordings, sampleRate, null, false);
            }

            private void SetSims(Hare.Geometry.Point[] receivers, double[][] recordings, double sampleRate,
                double? maxFrequency, bool pml)
            {
                if (sampleRate <= 0 || double.IsNaN(sampleRate) || double.IsInfinity(sampleRate))
                    throw new ArgumentOutOfRangeException(nameof(sampleRate));
                if (receivers == null || recordings == null || recordings.Length == 0 || receivers.Length != recordings.Length ||
                    recordings[0] == null || recordings[0].Length < 2 || recordings.Any(signal => signal == null || signal.Length != recordings[0].Length))
                    throw new ArgumentException("Supply one equally sized pressure recording per receiver, with at least two samples.", nameof(recordings));

                Receiver_Choice.Items.Clear();
                result_signals = recordings;
                eigenSampleRate = sampleRate;
                eigenResultMaxFrequency = maxFrequency;
                eigenResultPml = pml;
                Chosenfreq = 0;
                EigenFrequencies.Items.Clear();
                Find_EigenFrequencies(receivers.ToList());

                int previousBand = ResponseBand.SelectedIndex;
                ResponseBand.Items.Clear();
                ResponseBand.Items.Add("Broadband");
                foreach (double center in responseCenters)
                {
                    if (center > (maxFrequency ?? double.PositiveInfinity) || center * thirdOctaveEdge >= Math.Round(sampleRate) / 2)
                        break;
                    ResponseBand.Items.Add($"{center:g} Hz");
                }
                ResponseBand.SelectedIndex = previousBand >= 0 && previousBand < ResponseBand.Items.Count ? previousBand : 0;

                Time = new double[result_signals[0].Length];
                for (int i = 0; i < Time.Length; i++) Time[i] = (double)i / eigenSampleRate;
                for (int i = 0; i < result_signals.Length; i++) Receiver_Choice.Items.Add(i.ToString());
                Receiver_Choice.SelectedIndex = 0;
                ResponseBand.Enabled = ResponseBand.Items.Count > 1;
                LockUserScale.Enabled = true;
            }

            private void Find_EigenFrequencies(List<Hare.Geometry.Point> Rec)
            {
                Eigen_Record = new SortedDictionary<string, List<Point>>();

                for (int c = 0; c < result_signals.Length; c++)
                {
                    System.Numerics.Complex[] fdom = Audio.Pach_SP.FFT_General(result_signals[c], 0);
                    double[] mag = new double[fdom.Length];
                    double[] real = new double[fdom.Length];
                    double[] imag = new double[fdom.Length];
                    double[] freq = new double[fdom.Length];
                    for (int i = 0; i < fdom.Length / 2; i++)
                    {
                        mag[i] = Utilities.AcousticalMath.SPL_Pressure(fdom[i].Magnitude);
                        real[i] = Utilities.AcousticalMath.SPL_Pressure(fdom[i].Real);
                        imag[i] = Utilities.AcousticalMath.SPL_Pressure(fdom[i].Imaginary);
                        freq[i] = ((double)i / fdom.Length * eigenSampleRate);
                    }

                    PopulateEigenFrequencies(Rec[c], mag, freq, "Magnitude");
                    PopulateEigenFrequencies(Rec[c], real, freq, "Real-Part");
                    PopulateEigenFrequencies(Rec[c], imag, freq, "Imaginary-Part");
                }

                IListItem[] l = new IListItem[EigenFrequencies.Items.Count];
                EigenFrequencies.Items.CopyTo(l, 0);
                l.Distinct();

                List<string> eigens = new List<string>();
                foreach (IListItem i in l)
                {
                    eigens.Add(i.ToString());
                }
                eigens.Sort();

                EigenFrequencies.Items.Clear();

                foreach (string i in eigens) EigenFrequencies.Items.Add(i);
            }

            double[] Time;
            double[][] result_signals;
            SortedDictionary<string, List<Point>> Eigen_Record;

            private void Update_Graph(object sender, EventArgs e)
            {
                int receiver = Receiver_Choice.SelectedIndex;
                if (result_signals == null || receiver < 0 || receiver >= result_signals.Length) return;

                int band = ResponseBand.SelectedIndex - 1;
                double[] response = result_signals[receiver];
                if (band >= 0)
                    response = Pach_SP.FIR_Third_Bandpass(response, band, (int)Math.Round(eigenSampleRate), 0);

                double max = double.NegativeInfinity;
                double min = double.PositiveInfinity;
                double[] SPL = Utilities.AcousticalMath.SPL_Pressure_Signal(response);
                for (int i = 0; i < SPL.Length; i++)
                {
                    min = Math.Min(min, SPL[i]);
                    max = Math.Max(max, SPL[i]);
                }

                TransientView.Plot.Clear();
                TransientView.Plot.Add.Signal(SPL, Time[1] - Time[0], ScottPlot.Colors.Blue);
                if (LockUserScale.Checked != true || !TransientView.Plot.Axes.LimitsHaveBeenSet)
                {
                    double bottom = Math.Max(min, -100);
                    TransientView.Plot.Axes.SetLimits(Time[0], Time[Time.Length - 1], bottom, Math.Max(bottom + 1, max * 1.2));
                }
                TransientView.Invalidate();

                System.Numerics.Complex[] fdom = Audio.Pach_SP.FFT_General(response, 0);
                double[] mag = new double[fdom.Length];
                double[] real = new double[fdom.Length];
                double[] imag = new double[fdom.Length];
                double[] freq = new double[fdom.Length];
                for (int i = 0; i < fdom.Length / 2; i++)
                {
                    mag[i] = Utilities.AcousticalMath.SPL_Pressure(fdom[i].Magnitude);
                    real[i] = Utilities.AcousticalMath.SPL_Pressure(fdom[i].Real);
                    imag[i] = Utilities.AcousticalMath.SPL_Pressure(fdom[i].Imaginary);
                    freq[i] = ((double)i / fdom.Length * eigenSampleRate);
                }

                double right = freq[freq.Length / 2 - 1] / 5;
                if (band >= 0) right = Math.Max(right, responseCenters[band] * thirdOctaveEdge);
                int visibleBins = band < 0 ? mag.Length / 10 :
                    Math.Min(freq.Length / 2, (int)Math.Ceiling(right * fdom.Length / eigenSampleRate));
                for (int i = 0; i < visibleBins; i++)
                {
                    max = Math.Max(max, mag[i]);
                    min = Math.Max(band >= 0 ? -100 : 0, Math.Min(min, Math.Min(mag[i], real[i])));
                }

                Frequency_View.Plot.Clear();

                ScottPlot.DataSources.ScatterSourceDoubleArray srcmag = new ScottPlot.DataSources.ScatterSourceDoubleArray(freq, mag);
                ScottPlot.DataSources.ScatterSourceDoubleArray srcreal = new ScottPlot.DataSources.ScatterSourceDoubleArray(freq, real);
                ScottPlot.DataSources.ScatterSourceDoubleArray srcimag = new ScottPlot.DataSources.ScatterSourceDoubleArray(freq, imag);
                ScottPlot.Plottables.Scatter Smag = new ScottPlot.Plottables.Scatter(srcmag);
                ScottPlot.Plottables.Scatter Sreal = new ScottPlot.Plottables.Scatter(srcreal);
                ScottPlot.Plottables.Scatter Simag = new ScottPlot.Plottables.Scatter(srcimag);
                Smag.MarkerStyle = new ScottPlot.MarkerStyle(ScottPlot.MarkerShape.None, 0);
                Sreal.MarkerStyle = new ScottPlot.MarkerStyle(ScottPlot.MarkerShape.None, 0);
                Simag.MarkerStyle = new ScottPlot.MarkerStyle(ScottPlot.MarkerShape.None, 0);
                Smag.Color = ScottPlot.Colors.Red;
                Sreal.Color = ScottPlot.Colors.Blue;
                Simag.Color = ScottPlot.Colors.Gray;

                Frequency_View.Plot.PlottableList.Add(Smag);
                Frequency_View.Plot.PlottableList.Add(Sreal);
                Frequency_View.Plot.PlottableList.Add(Simag);
                Frequency_View.Plot.Add.VerticalLine(Chosenfreq, 3, ScottPlot.Colors.Black);
                if (LockUserScale.Checked != true || !Frequency_View.Plot.Axes.LimitsHaveBeenSet)
                    Frequency_View.Plot.Axes.SetLimits(0, right > 0 ? right : eigenSampleRate / 2, min, Math.Max(min + 1, max * 1.2));
                Frequency_View.Invalidate();
            }

            public void PopulateEigenFrequencies(Hare.Geometry.Point rec, double[] mag, double[] freq, string functiontype)
            {
                MathNet.Numerics.Interpolation.CubicSpline CS = MathNet.Numerics.Interpolation.CubicSpline.InterpolateAkima(freq, mag);

                for (double f = freq[0]; f < freq[freq.Length / 10]; f += 10)
                {
                    double f_ = f + 10;
                    double v = CS.Differentiate(f);
                    double vf = CS.Differentiate(f_);

                    if (v > 0 && vf < 0)
                    {
                        //Look closer - find the exact frequency.
                        for (double f1 = f; f1 < f_; f1 += 1)
                        {
                            double v1 = CS.Differentiate(f1);
                            double v1f = CS.Differentiate(f1 + 1);
                            if (v1 > 0 && v1f < 0)
                            {
                                double eigen = v1 < -v1f ? Math.Ceiling(f1) : Math.Floor(f1 + 1);
                                string s = "";
                                if (eigen < 100) s = "00";
                                else if (eigen < 1000) s = "0";
                                s = s + string.Format("{0} hz. {1}", eigen, functiontype);

                                List<Point> entries;
                                if (Eigen_Record.TryGetValue(s, out entries))
                                {
                                    entries.Add(rec);
                                }
                                else
                                {
                                    Eigen_Record.Add(s, new List<Point> { rec });
                                    EigenFrequencies.Items.Add(s);
                                }
                            }
                        }
                    }
                }
            }

            private void Receiver_Choice_SelectedIndexChanged(object sender, EventArgs e)
            {
                Update_Graph(sender, e);
            }

            private void Export_Scat_Click(object sender, EventArgs e)
            {
                Eto.Forms.SaveFileDialog SaveCSV = new Eto.Forms.SaveFileDialog();

                SaveCSV.Filters.Add(" Comma Separated Value (*.csv) |*.csv");

                if (SaveCSV.ShowDialog(this) == DialogResult.Ok)
                {
                    System.IO.TextWriter tw = new System.IO.StreamWriter(System.IO.File.Open(SaveCSV.FileName, System.IO.FileMode.Create));
                    tw.WriteLine("Frequency(hz.), 2d Scattering Coef, X Scattering Coef, Y Scattering Coef");
                    for (int i = 0; i < Scattering.Length; i++)
                    {
                        tw.WriteLine(string.Format("{0},{1},{2},{3}", i * samplefrequency / (Scattering.Length), Scattering[i], ScatteringX[i], ScatteringY[i]));
                    }
                    tw.Close();
                    tw.Dispose();
                }

            }

            private void Export_Signal_Click(object sender, EventArgs e)
            {
                Eto.Forms.SaveFileDialog SaveWave = new Eto.Forms.SaveFileDialog();

                SaveWave.Filters.Add(" Wave Audio (*.wav) |*.wav");

                float[][] RR = new float[result_signals.Length][];
                int maxlength = 0;
                for (int j = 0; j < result_signals.Length; j++) maxlength = Math.Max(result_signals[j].Length, maxlength);
                for (int j = 0; j < result_signals.Length; j++) result_signals[j] = new double[maxlength];

                for (int j = 0; j < result_signals[0].Length; j++)
                {
                    for (int c = 0; c < result_signals.Length; c++) RR[c][j] = (j > result_signals[c].Length - 1) ? 0 : (float)result_signals[c][j];
                }

                if (SaveWave.ShowDialog(this) == DialogResult.Ok)
                {
                    Audio.Pach_SP.Wave.Write(RR, (int)eigenSampleRate, SaveWave.FileName, 24);
                }
            }

            double Chosenfreq;

            private void EigenFrequencies_SelectedIndexChanged(object sender, EventArgs e)
            {
                int index = EigenFrequencies.SelectedIndex;
                if (index < 0 || index >= EigenFrequencies.Items.Count) return;
                string s = EigenFrequencies.Items[index].ToString();
                Chosenfreq = double.Parse(s.Split(" "[0])[0]);
                Update_Graph(sender, e);

                List<Point> pts;
                if (Eigen_Record.TryGetValue(s, out pts))
                {
                    if (Eigen_View == null) Eigen_View = new EigenConduit();
                    Eigen_View.Populate(pts);
                }

                Frequency_Selection.Value = Chosenfreq;
                Freq_Max.Value = eigenResultMaxFrequency ?? 62.5 * Utilities.Numerics.rt2 * Math.Pow(2, Eigen_Extent.SelectedIndex);
                VisualPML.Checked = eigenResultMaxFrequency.HasValue ? eigenResultPml : EigenPML.Checked;
            }
            #endregion

            private Eto.Forms.SelectFolderDialog FileLocation = new SelectFolderDialog();
            private void SetFolder_Click(object sender, EventArgs e)
            {
                if (FileLocation.ShowDialog(this) == DialogResult.Ok)
                {
                    Folder_Status.Text = FileLocation.Directory;
                }
            }

            double[] Scattering;
            double[] ScatteringX;
            double[] ScatteringY;
            Numeric.TimeDomain.Microphone_Compact MicS;
            //List<System.Numerics.Complex[]> FFTs;
            double d_f = 2;
            int omit;
            //System.Numerics.Complex[][] FS2;
            //System.Numerics.Complex[][] FF2;
            //System.Numerics.Complex[][] FSFF;
            System.IO.MemoryMappedFiles.MemoryMappedFile[] FFTs;
            System.IO.MemoryMappedFiles.MemoryMappedFile[] FC2;
            System.IO.MemoryMappedFiles.MemoryMappedFile[] FE2;
            System.IO.MemoryMappedFiles.MemoryMappedFile[] FSFF;

            private async void CalculateScattering_Click(object sender, EventArgs e)
            {
                //Chosenfreq = 0;
                double radius = (double)ScatteringRadius.Value;
                double t = 5 * (radius + (double)Sample_Depth.Value) / C_Sound() * 1000;
                LabCenter = Utilities.RCPachTools.HarePointToModel(new Hare.Geometry.Point(0, 0, (double)Sample_Depth.Value));

                if (FC2 != null)
                {
                    for (int i = 0; i < FC2.Length; i++)
                    {
                        if (FC2[i] != null) FC2[i].Dispose();
                        if (FE2[i] != null) FE2[i].Dispose();
                        if (FSFF[i] != null) FSFF[i].Dispose();
                        if (i < FFTs.Length) if (FFTs[i] != null) FFTs[i].Dispose();
                    }
                }
                if (Analysis_Technique.SelectedIndex == 0)
                {
                    List<double> dir = new List<double>();
                    if (Scat_Dir_00.Checked.Value) dir.Add(0);
                    if (Scat_Dir_15.Checked.Value) dir.Add(15 * Math.PI / 180);
                    if (Scat_Dir_30.Checked.Value) dir.Add(30 * Math.PI / 180);
                    if (Scat_Dir_45.Checked.Value) dir.Add(45 * Math.PI / 180);
                    if (Scat_Dir_60.Checked.Value) dir.Add(60 * Math.PI / 180);
                    if (Scat_Dir_75.Checked.Value) dir.Add(75 * Math.PI / 180);

                    double fs = 62.5 * Utilities.Numerics.rt2 * Math.Pow(2, ScatLimit.SelectedIndex);
                    t += 60 / fs;

                    Source[] Src = new Source[dir.Count];
                    for (int i = 0; i < dir.Count; i++)
                    {
                        //double d = radius * 1.2;
                        //double incr = 343 / (fs * 6);
                        //d /= incr;

                        //List<Source> Srcs = new System.Collections.Generic.List<Source>();

                        //for(int j = 0; j < d; j ++)
                        //{
                        //    double jx = j * incr;
                        //    double z = 1.2 * (radius);
                        //    for (int k = 0; k < d; k ++)
                        //    {
                        //        double ky = k * incr;
                        //        Srcs.Add(new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z) + new Hare.Geometry.Vector(jx, ky, z), i, false));
                        //        Srcs.Add(new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z) + new Hare.Geometry.Vector(jx, -ky, z), i, false));
                        //        Srcs.Add(new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z) + new Hare.Geometry.Vector(-jx, ky, z), i, false));
                        //        Srcs.Add(new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z) + new Hare.Geometry.Vector(-jx, -ky, z), i, false));
                        //    }
                        //}
                        //Src = Srcs.ToArray();
                        Src[i] = new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, Utilities.RCPachTools.ModelPointToHare(LabCenter) + new Hare.Geometry.Vector(Math.Sin(dir[i]), 0, Math.Cos(dir[i])) * 10, i, false);
                    }
                    List<Hare.Geometry.Point> Rec = new List<Hare.Geometry.Point>();


                    Polygon_Scene Rm = RCPachTools.Get_Poly_Scene(Medium.RelHumidity, false, Medium.Temp_Celsius, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency);
                    if (Rm == null || !Rm.Complete) return;
                    if (!await FitSceneMaterialsAsync(Rm, fs)) return;

                    Rm.partition();
                    Empty_Scene Rm_Ctrl = new Empty_Scene(Medium.Temp_Celsius, Medium.RelHumidity, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency, true, Rm.Min(), Rm.Max());
                    Rm_Ctrl.PointsInScene(new List<Hare.Geometry.Point> { Rm.Min(), Rm.Max() });
                    Rm_Ctrl.partition();

                    if (!Rm.Complete && Rm_Ctrl.Complete) return;

                    Numeric.TimeDomain.Signal_Driver_Compact SD = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Sine_Pulse, fs, 1, Src);

                    Numeric.TimeDomain.Microphone_Compact Mic = new Numeric.TimeDomain.Microphone_Compact();
                    double laboratoryheight = radius * 1.2;
                    Numeric.TimeDomain.Acoustic_Compact_FDTD FDTDS = new Numeric.TimeDomain.Acoustic_Compact_FDTD(Rm, ref SD, ref Mic, fs, t, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.ScatteringLab, Utilities.RCPachTools.ModelPointToHare(LabCenter), radius * 2.4, radius * 2.4, laboratoryheight + Sample_Depth.Value, true);
                    long size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of first model, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");
                    FDTDS.RuntoCompletion();
                    Mic.reset();
                    double[][] result_control = new double[Mic.X.Length][];
                    samplefrequency = FDTDS.SampleFrequency;
                    double dx = FDTDS.dx, dy = FDTDS.dy, dz = FDTDS.dz;

                    Numeric.TimeDomain.Signal_Driver_Compact SDf = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Sine_Pulse, fs, 1, Src);
                    Numeric.TimeDomain.Microphone_Compact Micf = new Numeric.TimeDomain.Microphone_Compact();
                    Numeric.TimeDomain.Acoustic_Compact_FDTD FDTDF = new Numeric.TimeDomain.Acoustic_Compact_FDTD(Rm_Ctrl, ref SDf, ref Micf, fs, t, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.ScatteringLab, Utilities.RCPachTools.ModelPointToHare(LabCenter), radius * 2.4, radius * 2.4, laboratoryheight + Sample_Depth.Value, true);
                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of second model, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");
                    FDTDF.RuntoCompletion();
                    Micf.reset();
                    double[][] result_signals = new double[Mic.X.Length][];

                    omit = SD.Z[0];

                    for (int i = 0; i < result_control.Length; i++)
                    {
                        result_control[i] = Mic.Recordings(i, omit + Mic.Z[i]);
                        result_signals[i] = Micf.Recordings(i, omit + Mic.Z[i]);
                    }

                    //Micf and Mic signals do not match in length - Let's make sure that the points really all match up, how they match up, and then let's prevent an array screw up.
                    int len = Math.Min(result_signals.Length, result_control.Length);

                    //Calculate Scattering Coefficients

                    //Zero packing
                    for (int i = 0; i < len; i++)
                    {
                        Array.Resize(ref result_control[i], (int)(samplefrequency / 2));
                        Array.Resize(ref result_signals[i], (int)(samplefrequency / 2));
                    }

                    Freq_Trackbar1.MaxValue = (int)Math.Round(fs * 2.0);
                    Freq_Trackbar2.MaxValue = (int)Math.Round(fs * 2.0);
                    //Freq_Trackbar1.MaxValue = (int)(samplefrequency / 10);
                    //Freq_Trackbar2.MaxValue = (int)(samplefrequency / 10);

                    System.Numerics.Complex[][] FCtrl = new System.Numerics.Complex[len][];
                    System.Numerics.Complex[][] FExp = new System.Numerics.Complex[len][];

                    for (int i = 0; i < len; i++)
                    {
                        FCtrl[i] = Audio.Pach_SP.FFT_General(result_control[i], 0);
                        FExp[i] = Audio.Pach_SP.FFT_General(result_signals[i], 0);
                    }

                    Scattering = new double[FCtrl[0].Length];
                    ScatteringX = new double[FCtrl[0].Length];
                    ScatteringY = new double[FCtrl[0].Length];
                    FE2 = new System.IO.MemoryMappedFiles.MemoryMappedFile[len];
                    FC2 = new System.IO.MemoryMappedFiles.MemoryMappedFile[len];
                    FSFF = new System.IO.MemoryMappedFiles.MemoryMappedFile[len];

                    System.Numerics.Complex[] sumFC2 = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFE2 = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFSFF = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFC2X = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFE2X = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFSFFX = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFC2Y = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFE2Y = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFSFFY = new System.Numerics.Complex[(int)(samplefrequency / 2)];

                    for (int i = 0; i < len; i++)
                    {
                        FC2[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FC2" + i.ToString(), (int)(samplefrequency / 2) * 16);
                        FE2[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FE2" + i.ToString(), (int)(samplefrequency / 2) * 16);
                        FSFF[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FSFF" + i.ToString(), (int)(samplefrequency / 2) * 16);
                        System.IO.BinaryWriter fs2writer = new System.IO.BinaryWriter(FC2[i].CreateViewStream());
                        System.IO.BinaryWriter ff2writer = new System.IO.BinaryWriter(FE2[i].CreateViewStream());
                        System.IO.BinaryWriter fsffwriter = new System.IO.BinaryWriter(FSFF[i].CreateViewStream());

                        for (int j = 0; j < (int)(samplefrequency / 2); j++)
                        {
                            System.Numerics.Complex fc2 = System.Numerics.Complex.Pow(FCtrl[i][j].Magnitude, 2);
                            System.Numerics.Complex fe2 = System.Numerics.Complex.Pow(FExp[i][j].Magnitude, 2);
                            System.Numerics.Complex fsff = FExp[i][j] * System.Numerics.Complex.Conjugate(FCtrl[i][j]);

                            fs2writer.Write(fc2.Real);
                            fs2writer.Write(fc2.Imaginary);
                            ff2writer.Write(fe2.Real);
                            ff2writer.Write(fe2.Imaginary);
                            fsffwriter.Write(fsff.Real);
                            fsffwriter.Write(fsff.Imaginary);

                            sumFC2[j] += fc2;
                            sumFE2[j] += fe2;
                            sumFSFF[j] += fsff;

                            if (Math.Abs(Mic.grid_template[i].y) < 0.1)
                            {
                                sumFC2X[j] += fc2;
                                sumFE2X[j] += fe2;
                                sumFSFFX[j] += fsff;
                            }
                            if (Math.Abs(Mic.grid_template[i].x) < 0.1)
                            {
                                sumFC2Y[j] += fc2;
                                sumFE2Y[j] += fe2;
                                sumFSFFY[j] += fsff;
                            }
                        }
                        fs2writer.Close();
                        ff2writer.Close();
                        fsffwriter.Close();
                        fs2writer.Dispose();
                        ff2writer.Dispose();
                        fsffwriter.Dispose();
                    }

                    double denom = 0;

                    for (int j = 0; j < (int)(samplefrequency / 2); j++)
                    {
                        Scattering[j] = 1 - Math.Pow(sumFSFF[j].Magnitude, 2) / ((sumFC2[j] * sumFE2[j]).Real);
                        ScatteringX[j] = 1 - Math.Pow(sumFSFFX[j].Magnitude, 2) / ((sumFC2X[j] * sumFE2X[j]).Real);
                        ScatteringY[j] = 1 - Math.Pow(sumFSFFY[j].Magnitude, 2) / ((sumFC2Y[j] * sumFE2Y[j]).Real);
                    }

                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of coefficient calcs, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    ///Add Balloon plot aparatus
                    List<Hare.Geometry.Point> pts = new List<Hare.Geometry.Point>();

                    FFTs = new System.IO.MemoryMappedFiles.MemoryMappedFile[Mic.X.Length];

                    for (int i = 0; i < Mic.X.Length; i++)
                    {
                        double[] Reflection = Mic.Recordings(i, omit);
                        if (Reflection.Length < 8192) Array.Resize(ref Reflection, omit + Reflection.Length);

                        System.Numerics.Complex[] fft = Audio.Pach_SP.FFT_General(Reflection, 0);
                        FFTs[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FFT" + i.ToString(), fft.Length * 16);
                        System.IO.BinaryWriter FFTwriter = new System.IO.BinaryWriter(FFTs[i].CreateViewStream());
                        d_f = samplefrequency / fft.Length;

                        for (int j = 0; j < fft.Length; j++)
                        {
                            FFTwriter.Write(fft[j].Real);
                            FFTwriter.Write(fft[j].Imaginary);
                        }
                        pts.Add(FDTDF.RDD_Location(Mic.X[i], Mic.Y[i], Mic.Z[i]) + Utilities.RCPachTools.ModelPointToHare(LabCenter));
                        FFTwriter.Close(); FFTwriter.Dispose();
                    }

                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of balloon points, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    Hemisphere_Plot SPS = new Hemisphere_Plot(Utilities.RCPachTools.ModelPointToHare(LabCenter));
                    if (SP == null) SP = new HemisphereConduit(SPS, Utilities.RCPachTools.ModelPointToHare(LabCenter), scatterscale, new double[2] { scatcolorlayout.Min, scatcolorlayout.Max });
                    else SP.plot = SPS;

                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of balloon construction, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    MicS = Mic;
                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of simulation, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");
                }
                else if (Analysis_Technique.SelectedIndex == 1)
                {
                    ///BEM Implementation
                    List<double> dir = new List<double>();
                    if (Scat_Dir_00.Checked.Value) dir.Add(0);
                    if (Scat_Dir_15.Checked.Value) dir.Add(15 * Math.PI / 180);
                    if (Scat_Dir_30.Checked.Value) dir.Add(30 * Math.PI / 180);
                    if (Scat_Dir_45.Checked.Value) dir.Add(45 * Math.PI / 180);
                    if (Scat_Dir_60.Checked.Value) dir.Add(60 * Math.PI / 180);
                    if (Scat_Dir_75.Checked.Value) dir.Add(75 * Math.PI / 180);

                    samplefrequency = 62.5 * Utilities.Numerics.rt2 * Math.Pow(2, ScatLimit.SelectedIndex);

                    double fs = 62.5 * Utilities.Numerics.rt2 * Math.Pow(2, ScatLimit.SelectedIndex);
                    t += 60 / fs;

                    Source[] Src = new Source[dir.Count];
                    for (int i = 0; i < dir.Count; i++)
                    {
                        double d = radius * 1.2;
                        double incr = 343 / (fs * 6);
                        d /= incr;

                        List<Source> Srcs = new System.Collections.Generic.List<Source>();

                        Src[i] = new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, Utilities.RCPachTools.ModelPointToHare(LabCenter) + new Hare.Geometry.Vector(Math.Sin(dir[i]), 0, Math.Cos(dir[i])) * 10 + new Hare.Geometry.Vector(0, 0, (double)Sample_Depth.Value), i, false);
                    }
                    List<Hare.Geometry.Point> Rec = new List<Hare.Geometry.Point>();

                    Polygon_Scene Rm = RCPachTools.Get_Poly_Scene(Medium.RelHumidity, false, Medium.Temp_Celsius, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency);
                    if (Rm == null || !Rm.Complete) return;
                    if (!await FitSceneMaterialsAsync(Rm, fs)) return;

                    Rm.partition();
                    Polygon_Scene Rm_Ctrl = new Polygon_Scene(Medium.Temp_Celsius, Medium.RelHumidity, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency, true);

                    Point[][][] Ctrl = new Point[1][][];
                    Ctrl[0] = new Point[1][];
                    Ctrl[0][0] = new Point[4] { new Point(radius, radius, Sample_Depth.Value), new Point(radius, -radius, Sample_Depth.Value), new Point(-radius, -radius, Sample_Depth.Value), new Point(-radius, radius, Sample_Depth.Value) };
                    List<Environment.Material> ctrlMAT = new List<Environment.Material>();
                    ctrlMAT.Add(new Environment.Basic_Material(new double[8] { 0, 0, 0, 0, 0, 0, 0, 0 }));
                    List<Environment.Scattering> ctrlScat = new List<Environment.Scattering>();
                    ctrlScat.Add(new Environment.Lambert_Scattering(new double[8] { 0, 0, 0, 0, 0, 0, 0, 0 }));
                    List<double[]> ctrltrans = new List<double[]>();
                    ctrltrans.Add(new double[8] { 0, 0, 0, 0, 0, 0, 0, 0 });
                    Rm_Ctrl.Construct(Ctrl, ctrlMAT, ctrlScat, ctrltrans);

                    //Empty_Scene Rm_Ctrl = new Empty_Scene(Medium.Temp_Celsius, Medium.RelHumidity, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency, true, Rm.Min(), Rm.Max());
                    //Rm_Ctrl.PointsInScene(new List<Hare.Geometry.Point> { Rm.Min(), Rm.Max() });
                    Rm_Ctrl.partition();

                    if (!Rm.Complete && Rm_Ctrl.Complete) return;

                    Hemisphere_Plot SPS = new Hemisphere_Plot(Utilities.RCPachTools.ModelPointToHare(LabCenter));
                    if (SP == null) SP = new HemisphereConduit(SPS, Utilities.RCPachTools.ModelPointToHare(LabCenter), scatterscale, new double[2] { scatcolorlayout.Min, scatcolorlayout.Max });
                    else SP.plot = SPS;

                    Receiver_Bank R = new Receiver_Bank(SPS.Vertices, Src[0], Rm, 1000, 1000, Receiver_Bank.Type.Stationary, false);

                    List<List<System.Numerics.Complex>> fdoms = new List<List<System.Numerics.Complex>>();
                    List<List<System.Numerics.Complex>> fdomf = new List<List<System.Numerics.Complex>>();
                    for (int v = 0; v < SPS.Vertices.Length; v++)
                    {
                        fdoms.Add(new List<System.Numerics.Complex>());
                        fdomf.Add(new List<System.Numerics.Complex>());
                    }

                    double f = 16 * Math.Pow(2, 0 / 12);
                    List<double> freq = new List<double>();

                    for (int i = 0; f < samplefrequency / 2; i++)
                    {
                        f = 16 * Math.Pow(2, i / 12);
                        freq.Add(f);
                        Simulation.BoundaryElementSimulation_FreqDom BEMS = new Simulation.BoundaryElementSimulation_FreqDom(Rm, Src[0], R, new double[1] { f });
                        BEMS.Begin();
                        do { System.Threading.Thread.Sleep(100); } while (BEMS.ThreadState() != System.Threading.ThreadState.Stopped);
                        BEMS.Combine_ThreadLocal_Results();
                        Simulation.BoundaryElementSimulation_FreqDom BEMF = new Simulation.BoundaryElementSimulation_FreqDom(Rm_Ctrl, Src[0], R, new double[1] { f });
                        BEMF.Begin();
                        do { System.Threading.Thread.Sleep(100); } while (BEMF.ThreadState() != System.Threading.ThreadState.Stopped);
                        BEMF.Combine_ThreadLocal_Results();

                        for (int s = 0; s < SPS.Vertices.Length; s++)
                        {
                            fdoms[s].Add(BEMS.Results[0][s]);
                            fdomf[s].Add(BEMF.Results[0][s]);
                        }
                    }
                    //Numeric.TimeDomain.Signal_Driver_Compact SD = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Sine_Pulse, fs, 1, Src);

                    //Numeric.TimeDomain.Microphone_Compact Mic = new Numeric.TimeDomain.Microphone_Compact();
                    //Numeric.TimeDomain.Acoustic_Compact_FDTD FDTDS = new Numeric.TimeDomain.Acoustic_Compact_FDTD(Rm, ref SD, ref Mic, fs, t, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.ScatteringLab, Utilities.RCPachTools.RPttoHPt(LabCenter), radius * 2.4, radius * 2.4, radius * 1.2 + (double)Sample_Depth.Value);
                    //long size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    //Rhino.RhinoApp.WriteLine("At end of first model, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");
                    //FDTDS.RuntoCompletion();
                    //Mic.reset();
                    //double[][] result_control = new double[Mic.X.Length][];
                    //samplefrequency = FDTDS.SampleFrequency;
                    //double dx = FDTDS.dx, dy = FDTDS.dy, dz = FDTDS.dz;

                    //Numeric.TimeDomain.Signal_Driver_Compact SDf = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Sine_Pulse, fs, 1, Src);
                    //Numeric.TimeDomain.Microphone_Compact Micf = new Numeric.TimeDomain.Microphone_Compact();
                    //Numeric.TimeDomain.Acoustic_Compact_FDTD FDTDF = new Numeric.TimeDomain.Acoustic_Compact_FDTD(Rm_Ctrl, ref SDf, ref Micf, fs, t, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.ScatteringLab, Utilities.RCPachTools.RPttoHPt(LabCenter), radius * 2.4, radius * 2.4, radius * 1.2 + (double)Sample_Depth.Value, true, (double)Sample_Depth.Value);
                    //size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    //Rhino.RhinoApp.WriteLine("At end of second model, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");
                    //FDTDF.RuntoCompletion();
                    //Micf.reset();
                    //double[][] result_signals = new double[Mic.X.Length][];

                    //omit = SD.Z[0];

                    //for (int i = 0; i < result_control.Length; i++)
                    //{
                    //    result_control[i] = Mic.Recordings(i, omit + Mic.Z[i]);
                    //    result_signals[i] = Micf.Recordings(i, omit + Mic.Z[i]);
                    //}


                    //Micf and Mic signals do not match in length - Let's make sure that the points really all match up, how they match up, and then let's prevent an array screw up.
                    //int len = Math.Min(result_signals.Length, result_control.Length);

                    //Calculate Scattering Coefficients

                    //Zero packing
                    //for (int i = 0; i < len; i++)
                    //{
                    //    Array.Resize(ref result_control[i], (int)(samplefrequency / 2));
                    //    Array.Resize(ref result_signals[i], (int)(samplefrequency / 2));
                    //}

                    ////Freq_Trackbar1.MaxValue = (int)(SPS.Vertices.Length / 60);
                    ////Freq_Trackbar2.MaxValue = (int)(SPS.Vertices.Length / 60);
                    ////Freq_Trackbar1.Value = (int)(Freq_Trackbar1.MaxValue * 0.4);
                    ////Freq_Trackbar2.Value = (int)(Freq_Trackbar2.MaxValue * 0.8);
                    double upperCenter = 62.5 * Math.Pow(2, ScatLimit.SelectedIndex);
                    double lowerFrequency = upperCenter / Math.Sqrt(2.0);
                    double upperFrequency = upperCenter * Math.Sqrt(2.0);

                    int sliderMax = Math.Max(1, (int)Math.Ceiling(upperFrequency / d_f));

                    Freq_Trackbar1.MinValue = 0;
                    Freq_Trackbar2.MinValue = 0;

                    Freq_Trackbar1.MaxValue = sliderMax;
                    Freq_Trackbar2.MaxValue = sliderMax;

                    Freq_Trackbar1.Value = Math.Max(0, Math.Min(sliderMax, (int)Math.Round(lowerFrequency / d_f)));
                    Freq_Trackbar2.Value = Math.Max(0, Math.Min(sliderMax, (int)Math.Round(upperFrequency / d_f)));
                    //System.Numerics.Complex[][] FCtrl = new System.Numerics.Complex[len][];
                    //System.Numerics.Complex[][] FExp = new System.Numerics.Complex[len][];

                    //for (int i = 0; i < SPS.Vertices.Length; i++)
                    //{
                    //    FCtrl[i] = Audio.Pach_SP.FFT_General(result_control[i], 0);
                    //    FExp[i] = Audio.Pach_SP.FFT_General(result_signals[i], 0);
                    //}

                    Scattering = new double[fdomf[0].Count];
                    ScatteringX = new double[fdomf[0].Count];
                    ScatteringY = new double[fdomf[0].Count];
                    FE2 = new System.IO.MemoryMappedFiles.MemoryMappedFile[SPS.Vertices.Length];
                    FC2 = new System.IO.MemoryMappedFiles.MemoryMappedFile[SPS.Vertices.Length];
                    FSFF = new System.IO.MemoryMappedFiles.MemoryMappedFile[SPS.Vertices.Length];

                    System.Numerics.Complex[] sumFC2 = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFE2 = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFSFF = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFC2X = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFE2X = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFSFFX = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFC2Y = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFE2Y = new System.Numerics.Complex[(int)(samplefrequency / 2)];
                    System.Numerics.Complex[] sumFSFFY = new System.Numerics.Complex[(int)(samplefrequency / 2)];

                    for (int i = 0; i < SPS.Vertices.Length; i++)
                    {
                        FC2[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FC2" + i.ToString(), (int)(samplefrequency / 2) * 16);
                        FE2[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FE2" + i.ToString(), (int)(samplefrequency / 2) * 16);
                        FSFF[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FSFF" + i.ToString(), (int)(samplefrequency / 2) * 16);
                        System.IO.BinaryWriter fs2writer = new System.IO.BinaryWriter(FC2[i].CreateViewStream());
                        System.IO.BinaryWriter ff2writer = new System.IO.BinaryWriter(FE2[i].CreateViewStream());
                        System.IO.BinaryWriter fsffwriter = new System.IO.BinaryWriter(FSFF[i].CreateViewStream());

                        for (int j = 0; j < fdomf[i].Count; j++)//(int)(samplefrequency / 2); j++)
                        {
                            System.Numerics.Complex fc2 = System.Numerics.Complex.Pow(fdomf[i][j].Magnitude, 2);
                            System.Numerics.Complex fe2 = System.Numerics.Complex.Pow(fdoms[i][j].Magnitude, 2);
                            System.Numerics.Complex fsff = fdoms[i][j] * System.Numerics.Complex.Conjugate(fdomf[i][j]);

                            fs2writer.Write(fc2.Real);
                            fs2writer.Write(fc2.Imaginary);
                            ff2writer.Write(fe2.Real);
                            ff2writer.Write(fe2.Imaginary);
                            fsffwriter.Write(fsff.Real);
                            fsffwriter.Write(fsff.Imaginary);

                            sumFC2[j] += fc2;
                            sumFE2[j] += fe2;
                            sumFSFF[j] += fsff;

                            if (Math.Abs(SPS.Vertices[i].y) < 0.1)
                            {
                                sumFC2X[j] += fc2;
                                sumFE2X[j] += fe2;
                                sumFSFFX[j] += fsff;
                            }
                            if (Math.Abs(SPS.Vertices[i].x) < 0.1)
                            {
                                sumFC2Y[j] += fc2;
                                sumFE2Y[j] += fe2;
                                sumFSFFY[j] += fsff;
                            }
                        }
                        fs2writer.Close();
                        ff2writer.Close();
                        fsffwriter.Close();
                        fs2writer.Dispose();
                        ff2writer.Dispose();
                        fsffwriter.Dispose();
                    }

                    double denom = 0;

                    for (int j = 0; j < (int)Scattering.Length; j++)
                    {
                        Scattering[j] = 1 - Math.Pow(sumFSFF[j].Magnitude, 2) / ((sumFC2[j] * sumFE2[j]).Real);
                        ScatteringX[j] = 1 - Math.Pow(sumFSFFX[j].Magnitude, 2) / ((sumFC2X[j] * sumFE2X[j]).Real);
                        ScatteringY[j] = 1 - Math.Pow(sumFSFFY[j].Magnitude, 2) / ((sumFC2Y[j] * sumFE2Y[j]).Real);
                    }

                    double size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of coefficient calcs, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    ///Add Balloon plot aparatus
                    List<Hare.Geometry.Point> pts = new List<Hare.Geometry.Point>();
                    FFTs = new System.IO.MemoryMappedFiles.MemoryMappedFile[SPS.Vertices.Length];

                    for (int i = 0; i < SPS.Vertices.Length; i++)
                    {
                        double[] real = new double[freq.Count];
                        double[] imag = new double[freq.Count];
                        for (int k = 0; k < freq.Count; k++)
                        {
                            real[k] = fdoms[i][k].Real;
                            imag[k] = fdoms[i][k].Imaginary;
                        }

                        MathNet.Numerics.Interpolation.CubicSpline splineR = MathNet.Numerics.Interpolation.CubicSpline.InterpolateAkima(freq, real);
                        MathNet.Numerics.Interpolation.CubicSpline splineI = MathNet.Numerics.Interpolation.CubicSpline.InterpolateAkima(freq, imag);

                        System.Numerics.Complex[] fft = new System.Numerics.Complex[8192];
                        for (int fr = 0; fr < 4096; fr++)
                        {
                            double freq_ = (fr + 1) * samplefrequency / 8192;
                            fft[fr] = new System.Numerics.Complex(splineR.Interpolate(freq_), splineI.Interpolate(freq_));
                            fft[8192 - fr - 1] = fft[fr];
                        }

                        FFTs[i] = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("FFT" + i.ToString(), fft.Length * 16);
                        System.IO.BinaryWriter FFTwriter = new System.IO.BinaryWriter(FFTs[i].CreateViewStream());
                        d_f = samplefrequency / fft.Length;

                        for (int j = 0; j < fft.Length; j++)
                        {
                            FFTwriter.Write(fft[j].Real);
                            FFTwriter.Write(fft[j].Imaginary);
                        }
                        pts.Add(SPS.Vertices[i]);
                        FFTwriter.Close(); FFTwriter.Dispose();
                    }

                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of balloon points, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of balloon construction, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    size = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    Rhino.RhinoApp.WriteLine("At end of simulation, using " + (double)size / (1024 * 1024 * 1024) + " gigabytes...");

                    //Polygon_Scene Rm = RCPachTools.Get_Poly_Scene(Medium.RelHumidity, false, Medium.Temp_Celsius, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency);
                    //Empty_Scene Rm_Ctrl = new Empty_Scene(Medium.Temp_Celsius, Medium.RelHumidity, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency, true, Rm.Min(), Rm.Max());
                    //Rm_Ctrl.PointsInScene(new List<Hare.Geometry.Point> { Rm.Min(), Rm.Max() });
                    //Rm_Ctrl.partition();

                    //if (!Rm.Complete && Rm_Ctrl.Complete) return;

                    //Hare.Geometry.Point ArrayCenter = new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z + (double)Sample_Depth.Value);

                    //Source[] Src = new Source[1] { new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z + radius + (double)Sample_Depth.Value), 0, false) };

                    //double fs = 62.5 * Utilities.Numerics.rt2 * Math.Pow(2, Analysis_Technique.SelectedIndex);

                    //Numeric.TimeDomain.Signal_Driver_Compact SD = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Sine_Pulse, fs, 1, Src);
                    //Numeric.TimeDomain.Microphone_Compact Mic = new Numeric.TimeDomain.Microphone_Compact();
                    //Numeric.TimeDomain.Acoustic_Compact_FDTD FDTDS = new Numeric.TimeDomain.Acoustic_Compact_FDTD(Rm, ref SD, ref Mic, fs, t, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.TransparencyLab, Utilities.RCPachTools.RPttoHPt(LabCenter), radius * 4, radius * 4, radius * 1.2 + (double)Sample_Depth.Value);
                    //FDTDS.RuntoCompletion();

                    //Numeric.TimeDomain.Signal_Driver_Compact SDf = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Sine_Pulse, fs, 1, Src);
                    //Numeric.TimeDomain.Microphone_Compact Micf = new Numeric.TimeDomain.Microphone_Compact();
                    //Numeric.TimeDomain.Acoustic_Compact_FDTD FDTDF = new Numeric.TimeDomain.Acoustic_Compact_FDTD(Rm_Ctrl, ref SDf, ref Micf, fs, t, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.ScatteringLab, Utilities.RCPachTools.RPttoHPt(LabCenter), radius * 4, radius * 4, radius * 1.2 + (double)Sample_Depth.Value);
                    //FDTDF.RuntoCompletion();

                    //int start = (int)Math.Round((2.25 * radius / Rm.Sound_speed(Src[0].Origin)) / FDTDS.dt);

                    //samplefrequency = FDTDS.SampleFrequency;

                    //Mic.reset();
                    //result_signals = Mic.Recordings()[0];

                    ////Calculate Scattering Coefficients
                    //double[][] TimeS = Mic.Recordings()[0];
                    //double[][] TimeF = Micf.Recordings()[0];

                    //System.Numerics.Complex[][] FS = new System.Numerics.Complex[TimeS.Length][];
                    //System.Numerics.Complex[][] FF = new System.Numerics.Complex[TimeS.Length][];

                    //for (int i = 0; i < TimeS.Length; i++)
                    //{
                    //    double[] ts = new double[TimeS[i].Length - start];
                    //    double[] tf = new double[TimeS[i].Length - start];
                    //    for (int ti = start; ti < TimeS[i].Length; ti++)
                    //    {
                    //        ts[ti - start] = TimeS[i][ti];
                    //        tf[ti - start] = TimeF[i][ti];
                    //    }
                    //    FS[i] = Audio.Pach_SP.FFT_General(ts, 0);
                    //    FF[i] = Audio.Pach_SP.FFT_General(TimeF[i], 0);
                    //}

                    //Scattering = new double[FS[0].Length];

                    //for (int i = 0; i < FS[0].Length; i++)
                    //{
                    //    System.Numerics.Complex sumFF2 = 0;

                    //    double mod = Math.Sin(i % 10 * Math.PI / 18);

                    //    for (int j = 0; j < FS.Length; j++)
                    //    {
                    //        sumFF2 += System.Numerics.Complex.Pow(FS[j][i], 2) / System.Numerics.Complex.Pow(FF[j][i], 2) * mod;
                    //    }

                    //    Scattering[i] = Utilities.AcousticalMath.SPL_Pressure(System.Numerics.Complex.Abs(sumFF2));
                    //}
                    /////Add Balloon plot aparatus
                    //List<Hare.Geometry.Point> pts = new List<Hare.Geometry.Point>();
                    //for (int i = 0; i < Mic.X.Length; i++)
                    //{
                    //    Hare.Geometry.Vector pt = FDTDS.RDD_Location(Mic.X[i], Mic.Y[i], Mic.Z[i]) - Utilities.RCPachTools.RPttoHPt(LabCenter);
                    //    pts.Add(new Hare.Geometry.Point(pt.dx, pt.dy, pt.dz));
                    //}

                    //Hemisphere_Plot SPS = new Hemisphere_Plot(new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z));//, 5 * Math.Sqrt(FDTDS.dx * FDTDS.dx + FDTDS.dy * FDTDS.dy + FDTDS.dz * FDTDS.dz));
                    //if (SP == null) SP = new HemisphereConduit(SPS, new Hare.Geometry.Point(LabCenter.X, LabCenter.Y, LabCenter.Z), scatterscale, new double[2] { scatcolorlayout.Min, scatcolorlayout.Max });
                    //MicS = Mic;
                }
                Update_Scattering_Graph(null, null);
            }

            Rhino.Geometry.Point3d LabCenter;
            bool LabCenterSet = false;
            private void Set_Origin_Click(object sender, EventArgs e)
            {
                Rhino.Geometry.Point3d pt;
                Rhino.Commands.Result rr = Rhino.Input.RhinoGet.GetPoint("Select the center point of the sample that you would like to analyze...", true, out pt);
                if (rr == Rhino.Commands.Result.Success) { LabCenter = pt; LabCenterSet = true; }
            }

            private void Update_Scattering_Graph(object sender, EventArgs e)
            {
                if (Scattering == null || Scattering.Length == 0) return;
                double max = Scattering.Max();

                ScatteringGraph.Plot.Clear();
                ScatteringGraph.Plot.Axes.SetLimits(12, samplefrequency / 10, 0, max > 1 ? max : 1);

                ScottPlot.Plottables.Signal S1 = ScatteringGraph.Plot.Add.Signal(Scattering, samplefrequency / (Scattering.Length), ScottPlot.Colors.Red);
                ScottPlot.Plottables.Signal S2 = ScatteringGraph.Plot.Add.Signal(ScatteringX, samplefrequency / (Scattering.Length), ScottPlot.Colors.Blue);
                ScottPlot.Plottables.Signal S3 = ScatteringGraph.Plot.Add.Signal(ScatteringY, samplefrequency / (Scattering.Length), ScottPlot.Colors.Green);

                S1.Label = "2D Scattering";
                S2.Label = "1D Scattering - X direction";
                S3.Label = "1D Scattering - Y direction";
                ScatteringGraph.Plot.Legend.OutlineStyle.Color = ScottPlot.Color.FromARGB(0);
                ScatteringGraph.Plot.Legend.ShadowFill.Color = ScottPlot.Color.FromARGB(0);
                ScatteringGraph.Plot.Legend.BackgroundFill.Color = ScottPlot.Color.FromARGB(0);
                ScatteringGraph.Plot.Legend.Alignment = ScottPlot.Alignment.UpperRight;
                ScatteringGraph.Plot.Legend.IsVisible = true;

                System.Numerics.Complex[] SWC = new System.Numerics.Complex[FFTs.Length];
                double[] SW = new double[FFTs.Length];

                //int[] F = new int[2] { (int)Math.Floor(Math.Min(Freq_Trackbar1.Value, Freq_Trackbar2.Value) * Scattering.Length / samplefrequency), (int)Math.Ceiling(Math.Max(Freq_Trackbar1.Value, Freq_Trackbar2.Value) * Scattering.Length / samplefrequency) };
                int[] F = new int[2] { (int)Math.Floor(Math.Min(Freq_Trackbar1.Value, Freq_Trackbar2.Value) /d_f), (int)Math.Ceiling(Math.Max(Freq_Trackbar1.Value, Freq_Trackbar2.Value) / d_f) };

                if (Scat_Param_Select.SelectedIndex == 0)
                {
                    for (int i = 0; i < FFTs.Length; i++)
                    {
                        System.IO.MemoryMappedFiles.MemoryMappedViewStream fftreader = FFTs[i].CreateViewStream();
                        fftreader.Position = F[0] * 16;
                        for (int f = F[0]; f < F[1]; f++)
                        {
                            byte[] R = new byte[8], I = new byte[8];
                            fftreader.Read(R, 0, 8);
                            fftreader.Read(I, 0, 8);
                            System.Numerics.Complex X = new System.Numerics.Complex(System.BitConverter.ToDouble(R, 0), System.BitConverter.ToDouble(I, 0));
                            SWC[i] += X * X;
                        }
                        fftreader.Dispose();
                        SW[i] = Pachyderm_Acoustic.Utilities.AcousticalMath.SPL_Intensity(SWC[i].Magnitude / (F[1] - F[0]));
                    }
                    double maxSW = SW.Max();

                    for (int i = 0; i < SW.Length; i++)
                    {
                        SW[i] -= maxSW;
                    }
                }
                else if (Scat_Param_Select.SelectedIndex == 1)
                {
                    System.Numerics.Complex[] sumFS2 = new System.Numerics.Complex[FFTs.Length], sumFF2 = new System.Numerics.Complex[FFTs.Length], sumFSFF = new System.Numerics.Complex[FFTs.Length];
                    for (int i = 0; i < FFTs.Length; i++)
                    {
                        sumFS2[i] = System.Numerics.Complex.Zero;
                        sumFF2[i] = System.Numerics.Complex.Zero;
                        sumFSFF[i] = System.Numerics.Complex.Zero;
                    }

                    for (int i = 0; i < FFTs.Length; i++)
                    {
                        System.IO.MemoryMappedFiles.MemoryMappedViewStream fs2reader = FC2[i].CreateViewStream();
                        System.IO.MemoryMappedFiles.MemoryMappedViewStream ff2reader = FE2[i].CreateViewStream();
                        System.IO.MemoryMappedFiles.MemoryMappedViewStream fsffreader = FSFF[i].CreateViewStream();
                        fs2reader.Position = F[0] * 16;
                        ff2reader.Position = F[0] * 16;
                        fsffreader.Position = F[0] * 16;

                        for (int f = F[0]; f < F[1]; f++)
                        {
                            byte[] R = new byte[8], I = new byte[8];
                            fs2reader.Read(R, 0, 8);
                            fs2reader.Read(I, 0, 8);
                            System.Numerics.Complex X = new System.Numerics.Complex(System.BitConverter.ToDouble(R, 0), System.BitConverter.ToDouble(I, 0));
                            sumFS2[i] += X;
                            ff2reader.Read(R, 0, 8);
                            ff2reader.Read(I, 0, 8);
                            X = new System.Numerics.Complex(System.BitConverter.ToDouble(R, 0), System.BitConverter.ToDouble(I, 0));
                            sumFF2[i] += X;
                            fsffreader.Read(R, 0, 8);
                            fsffreader.Read(I, 0, 8);
                            X = new System.Numerics.Complex(System.BitConverter.ToDouble(R, 0), System.BitConverter.ToDouble(I, 0));
                            sumFSFF[i] += X;
                        }

                        fs2reader.Dispose();
                        ff2reader.Dispose();
                        fsffreader.Dispose();
                    }

                    for (int i = 0; i < FFTs.Length; i++)
                    {
                        System.Numerics.Complex sumReflected = sumFSFF[i] / sumFF2[i];
                        System.Numerics.Complex Ratio = sumFF2[i] / sumFS2[i];
                        SW[i] = 100 * (1 - System.Numerics.Complex.Abs(sumReflected * sumReflected * Ratio)) / (F[1] - F[0]);
                    }
                }
                SP.Enabled = true;
                SP.Data_in(SW.ToArray(), new double[2] { scatcolorlayout.Min, scatcolorlayout.Max }, (double)ScatteringRadius.Value);
                ScatteringGraph.Invalidate();
            }

            private async void CalculateInsertionLoss_Click(object sender, EventArgs e)
            {
                double length = (double)IL_ChamberLength.Value;
                double width = (double)IL_ChamberWidth.Value;
                double height = (double)IL_ChamberHeight.Value;
                double apertureWidth = (double)IL_ApertureWidth.Value;
                double apertureHeight = (double)IL_ApertureHeight.Value;
                double tmax = (double)IL_Time.Value;

                if (apertureWidth >= width || apertureHeight >= height)
                {
                    MessageBox.Show("The aperture must be smaller than the chamber wall in both dimensions.", "Insertion Loss", MessageBoxButtons.OK);
                    return;
                }

                Polygon_Scene specimen = RCPachTools.Get_Poly_Scene(Medium.RelHumidity, false, Medium.Temp_Celsius, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency);

                if (specimen == null || !specimen.Complete)
                {
                    MessageBox.Show("No valid specimen geometry was found. Visible Pachyderm geometry should be positioned within the aperture around X = 0.", "Insertion Loss", MessageBoxButtons.OK);
                    return;
                }

                double highestCenter = 62.5 * Math.Pow(2, IL_Limit.SelectedIndex);
                double fmax = highestCenter * Utilities.Numerics.rt2;

                if (!await FitSceneMaterialsAsync(specimen, fmax)) return;

                CalculateInsertion.Enabled = false;

                try
                {
                    Point source = new Point(-0.72 * length, -0.18 * width, 0.21 * height);

                    Point[] sourceReceivers = new Point[]
                    {
            new Point(-0.20 * length, -0.27 * width, -0.23 * height),
            new Point(-0.31 * length,  0.23 * width,  0.16 * height),
            new Point(-0.42 * length, -0.07 * width,  0.30 * height),
            new Point(-0.53 * length,  0.30 * width, -0.11 * height),
            new Point(-0.64 * length, -0.24 * width,  0.04 * height),
            new Point(-0.77 * length,  0.07 * width, -0.28 * height),
            new Point(-0.36 * length,  0.04 * width, -0.04 * height),
            new Point(-0.59 * length,  0.17 * width,  0.26 * height)
                    };

                    Point[] receivingReceivers = new Point[]
                    {
            new Point(0.22 * length,  0.25 * width, -0.20 * height),
            new Point(0.33 * length, -0.21 * width,  0.19 * height),
            new Point(0.44 * length,  0.08 * width,  0.31 * height),
            new Point(0.55 * length, -0.29 * width, -0.13 * height),
            new Point(0.66 * length,  0.23 * width,  0.06 * height),
            new Point(0.76 * length, -0.06 * width, -0.27 * height),
            new Point(0.38 * length, -0.04 * width, -0.03 * height),
            new Point(0.61 * length, -0.16 * width,  0.25 * height)
                    };

                    Point[] receivers = sourceReceivers.Concat(receivingReceivers).ToArray();

                    Polygon_Scene BuildLabScene(Polygon_Scene installed)
                    {
                        List<Point[][]> model = new List<Point[][]>();
                        List<Environment.Material> materials = new List<Environment.Material>();
                        List<Environment.Scattering> scattering = new List<Environment.Scattering>();
                        List<double[]> transmission = new List<double[]>();
                        List<bool> curved = new List<bool>();
                        List<double[][]> kurvature = new List<double[][]>();
                        List<Vector[][]> frames = new List<Vector[][]>();

                        Environment.Material wallMaterial = new Environment.Basic_Material(new double[8] { 0.02, 0.02, 0.02, 0.02, 0.02, 0.02, 0.02, 0.02 });
                        Environment.Scattering wallScattering = new Environment.Lambert_Scattering(new double[8]);
                        double[] wallTransmission = new double[8];

                        void AddFace(Point[] face, Environment.Material material, Environment.Scattering scat, double[] trans)
                        {
                            Vector axis0 = face[1] - face[0];
                            axis0.Normalize();

                            Vector normal = Hare.Geometry.Hare_math.Cross(axis0, face[2] - face[0]);
                            normal.Normalize();

                            Vector axis1 = Hare.Geometry.Hare_math.Cross(normal, axis0);
                            axis1.Normalize();

                            model.Add(new Point[][] { face });
                            materials.Add(material);
                            scattering.Add(scat);
                            transmission.Add(trans);
                            curved.Add(false);
                            kurvature.Add(new double[][] { new double[2] });
                            frames.Add(new Vector[][] { new Vector[] { axis0, axis1 } });
                        }

                        double hw = width / 2;
                        double hh = height / 2;
                        double haw = apertureWidth / 2;
                        double hah = apertureHeight / 2;

                        //Outer shell
                        AddFace(new Point[] { new Point(-length, -hw, -hh), new Point(length, -hw, -hh), new Point(length, hw, -hh), new Point(-length, hw, -hh) }, wallMaterial, wallScattering, wallTransmission);
                        AddFace(new Point[] { new Point(-length, -hw, hh), new Point(-length, hw, hh), new Point(length, hw, hh), new Point(length, -hw, hh) }, wallMaterial, wallScattering, wallTransmission);

                        AddFace(new Point[] { new Point(-length, -hw, -hh), new Point(-length, -hw, hh), new Point(length, -hw, hh), new Point(length, -hw, -hh) }, wallMaterial, wallScattering, wallTransmission);
                        AddFace(new Point[] { new Point(-length, hw, -hh), new Point(length, hw, -hh), new Point(length, hw, hh), new Point(-length, hw, hh) }, wallMaterial, wallScattering, wallTransmission);

                        AddFace(new Point[] { new Point(-length, -hw, -hh), new Point(-length, hw, -hh), new Point(-length, hw, hh), new Point(-length, -hw, hh) }, wallMaterial, wallScattering, wallTransmission);
                        AddFace(new Point[] { new Point(length, -hw, -hh), new Point(length, -hw, hh), new Point(length, hw, hh), new Point(length, hw, -hh) }, wallMaterial, wallScattering, wallTransmission);

                        //Vertical partition surrounding the aperture
                        AddFace(new Point[] { new Point(0, -hw, -hh), new Point(0, -haw, -hh), new Point(0, -haw, hh), new Point(0, -hw, hh) }, wallMaterial, wallScattering, wallTransmission);
                        AddFace(new Point[] { new Point(0, haw, -hh), new Point(0, hw, -hh), new Point(0, hw, hh), new Point(0, haw, hh) }, wallMaterial, wallScattering, wallTransmission);
                        AddFace(new Point[] { new Point(0, -haw, -hh), new Point(0, haw, -hh), new Point(0, haw, -hah), new Point(0, -haw, -hah) }, wallMaterial, wallScattering, wallTransmission);
                        AddFace(new Point[] { new Point(0, -haw, hah), new Point(0, haw, hah), new Point(0, haw, hh), new Point(0, -haw, hh) }, wallMaterial, wallScattering, wallTransmission);

                        if (installed != null)
                        {
                            int polyCount = Math.Min(installed.Hare_Data.Polygon_Count, installed.AbsorptionValue.Count);

                            for (int i = 0; i < polyCount; i++)
                            {
                                Hare.Geometry.Polygon poly = installed.Hare_Data.Polys[i];
                                Point[] face = new Point[poly.VertextCT];

                                for (int j = 0; j < face.Length; j++)
                                    face[j] = new Point(poly.Points[j].x, poly.Points[j].y, poly.Points[j].z);

                                AddFace(face, installed.AbsorptionValue[i], installed.ScatteringValue[i], installed.TransmissionValue[i]);
                            }
                        }

                        Polygon_Scene scene = new Polygon_Scene(Medium.Temp_Celsius, Medium.RelHumidity, Medium.StaticPressure_hPa, Medium.Atten_Method.SelectedIndex, Medium.Edge_Frequency, true);
                        scene.Construct(model.ToArray(), materials, scattering, transmission, curved.ToArray(), kurvature.ToArray(), frames.ToArray());
                        return scene;
                    }

                    (double[][] recordings, double sampleFrequency) RunLab(Polygon_Scene scene)
                    {
                        Source[] src = new Source[]
                        {
                new GeodesicSource(new double[8] { 120, 120, 120, 120, 120, 120, 120, 120 }, source, 0, false)
                        };

                        Numeric.TimeDomain.Signal_Driver_Compact SD = new Numeric.TimeDomain.Signal_Driver_Compact(Numeric.TimeDomain.Signal_Driver_Compact.Signal_Type.Dirac_Pulse, fmax, 1, src);
                        Numeric.TimeDomain.Microphone_Compact Mic = new Numeric.TimeDomain.Microphone_Compact(receivers);

                        Numeric.TimeDomain.Acoustic_Compact_FDTD FVM = new Numeric.TimeDomain.Acoustic_Compact_FDTD(scene, ref SD, ref Mic, fmax, tmax, Numeric.TimeDomain.Acoustic_Compact_FDTD.GridType.Freefield, null, 0, 0, 0, false);

                        FVM.RuntoCompletion();
                        Mic.reset();

                        double[][] stored = Mic.Recordings()[0];
                        double[][] copy = new double[stored.Length][];
                        for (int i = 0; i < stored.Length; i++) copy[i] = stored[i].Clone() as double[];

                        return (copy, FVM.SampleFrequency);
                    }

                    Rhino.RhinoApp.CommandPrompt = "Insertion Loss: calculating open aperture reference...";

                    Polygon_Scene openScene = BuildLabScene(null);
                    (double[][] openSignals, double fsOpen) = RunLab(openScene);

                    openScene = null;

                    //The FVM grid is large. Do not retain the open-reference grid while
                    //constructing the installed case.
                    GC.Collect();
                    GC.WaitForPendingFinalizers();

                    Rhino.RhinoApp.CommandPrompt = "Insertion Loss: calculating installed specimen...";

                    Polygon_Scene installedScene = BuildLabScene(specimen);
                    (double[][] installedSignals, double fsInstalled) = RunLab(installedScene);

                    if (Math.Abs(fsOpen - fsInstalled) > fsOpen * 1E-6)
                        throw new InvalidOperationException("Open and installed laboratory grids produced different sample frequencies.");

                    int fftLength = 1;
                    int signalLength = Math.Max(openSignals.Max(s => s.Length), installedSignals.Max(s => s.Length));
                    while (fftLength < signalLength) fftLength <<= 1;

                    int maxBin = Math.Min(fftLength / 2 - 1, (int)Math.Floor(fmax * fftLength / fsOpen));

                    double[] sourceOpen = new double[maxBin + 1];
                    double[] sourceInstalled = new double[maxBin + 1];
                    double[] receiveOpen = new double[maxBin + 1];
                    double[] receiveInstalled = new double[maxBin + 1];

                    void AddEnergy(double[][] signals, double[] sourceEnergy, double[] receiveEnergy)
                    {
                        for (int m = 0; m < signals.Length; m++)
                        {
                            double[] signal = new double[fftLength];
                            Array.Copy(signals[m], signal, signals[m].Length);

                            System.Numerics.Complex[] spectrum = Audio.Pach_SP.FFT_General(signal, 0);

                            for (int f = 1; f <= maxBin; f++)
                            {
                                double e_= spectrum[f].Magnitude * spectrum[f].Magnitude;

                                if (m < sourceReceivers.Length) sourceEnergy[f] += e_;
                                else receiveEnergy[f] += e_;
                            }
                        }

                        for (int f = 1; f <= maxBin; f++)
                        {
                            sourceEnergy[f] /= sourceReceivers.Length;
                            receiveEnergy[f] /= receivingReceivers.Length;
                        }
                    }

                    AddEnergy(openSignals, sourceOpen, receiveOpen);
                    AddEnergy(installedSignals, sourceInstalled, receiveInstalled);

                    IL_Frequency = new double[maxBin];
                    IL_Direct = new double[maxBin];
                    IL_Normalized = new double[maxBin];

                    const double floor = 1E-300;

                    for (int f = 1; f <= maxBin; f++)
                    {
                        int i = f - 1;

                        IL_Frequency[i] = f * fsOpen / fftLength;

                        double ro = Math.Max(receiveOpen[f], floor);
                        double ri = Math.Max(receiveInstalled[f], floor);
                        double so = Math.Max(sourceOpen[f], floor);
                        double si = Math.Max(sourceInstalled[f], floor);

                        IL_Direct[i] = 10 * Math.Log10(ro / ri);
                        IL_Normalized[i] = 10 * Math.Log10((ro * si) / (ri * so));
                    }

                    (double insertion, double normalized) BandResult(double center, double edgeFactor)
                    {
                        double low = center / edgeFactor;
                        double high = center * edgeFactor;

                        double ro = 0, ri = 0, so = 0, si = 0;

                        for (int f = 1; f <= maxBin; f++)
                        {
                            double frequency = f * fsOpen / fftLength;
                            if (frequency < low || frequency >= high) continue;

                            ro += receiveOpen[f];
                            ri += receiveInstalled[f];
                            so += sourceOpen[f];
                            si += sourceInstalled[f];
                        }

                        if (high > fmax * 1.001 || ro <= 0 || ri <= 0 || so <= 0 || si <= 0)
                            return (double.NaN, double.NaN);

                        return
                        (
                            10 * Math.Log10(ro / ri),
                            10 * Math.Log10((ro * si) / (ri * so))
                        );
                    }

                    InsertionBandResults.Items.Clear();

                    double[] octaves = Utilities.AcousticalMath.OctaveCenters();
                    for (int i = 0; i < octaves.Length; i++)
                    {
                        (double insertion, double normalized) result = BandResult(octaves[i], Math.Sqrt(2));
                        if (double.IsNaN(result.insertion)) continue;

                        InsertionBandResults.Items.Add(string.Format("Octave {0:0} Hz: IL = {1:0.0} dB   Transfer = {2:0.0} dB", octaves[i], result.insertion, result.normalized));
                    }

                    double thirdEdge = Math.Pow(2, 1.0 / 6.0);
                    double[] thirds = Utilities.AcousticalMath.ThirdOctaveCenters();

                    for (int i = 0; i < thirds.Length; i++)
                    {
                        (double insertion, double normalized) result = BandResult(thirds[i], thirdEdge);
                        if (double.IsNaN(result.insertion)) continue;

                        InsertionBandResults.Items.Add(string.Format("1/3 Octave {0:0} Hz: IL = {1:0.0} dB   Transfer = {2:0.0} dB", thirds[i], result.insertion, result.normalized));
                    }

                    Update_Insertion_Graph();
                    Rhino.RhinoDoc.ActiveDoc?.Views.Redraw();
                    Rhino.RhinoApp.CommandPrompt = "Insertion Loss calculation complete.";
                }
                catch (Exception ex)
                {
                    Rhino.RhinoApp.WriteLine(ex.ToString());
                    MessageBox.Show("Insertion loss calculation failed:\n" + ex.Message, "Insertion Loss", MessageBoxButtons.OK);
                }
                finally
                {
                    CalculateInsertion.Enabled = true;
                }
            }

            private void Insertion_Output_Changed(object sender, EventArgs e)
            {
                Update_Insertion_Graph();
            }

            private void Update_Insertion_Graph()
            {
                if (IL_Frequency == null || IL_Direct == null || IL_Frequency.Length == 0) return;

                double[] values = IL_Param_Select.SelectedIndex == 1 ? IL_Normalized : IL_Direct;

                InsertionGraph.Plot.Clear();
                InsertionGraph.Plot.Title(IL_Param_Select.SelectedIndex == 1 ? "Normalized Transfer Loss" : "Insertion Loss", 10);
                InsertionGraph.Plot.XLabel("Frequency (Hz.)", 10);
                InsertionGraph.Plot.YLabel("Loss (dB)", 10);

                ScottPlot.Plottables.Scatter curve = InsertionGraph.Plot.Add.Scatter(IL_Frequency, values, ScottPlot.Colors.Red);
                curve.MarkerStyle.Shape = ScottPlot.MarkerShape.None;

                InsertionGraph.Plot.Axes.AutoScale();
                InsertionGraph.Invalidate();
            }

            private void Update_LabGuides()
            {
                c.labguide = true;
                c.hemianechoic = (Analysis_Technique.SelectedIndex == 0);
                c.radius = (double)this.ScatteringRadius.Value;
                c.depth = (double)this.Sample_Depth.Value;
                c.insertionguide = false;
            }

            private void Update_InsertionGuides()
            {
                c.labguide = false;
                c.insertionguide = true;
                c.chamberlength = (double)IL_ChamberLength.Value;
                c.chamberwidth = (double)IL_ChamberWidth.Value;
                c.chamberheight = (double)IL_ChamberHeight.Value;
                c.aperturewidth = (double)IL_ApertureWidth.Value;
                c.apertureheight = (double)IL_ApertureHeight.Value;
            }

            private void InsertionGuideParametersChanged(object sender, EventArgs e)
            {
                if (TabsPrime.SelectedPage != InsertionTab) return;
                Update_InsertionGuides();
                Rhino.RhinoDoc.ActiveDoc?.Views.Redraw();
            }

            private void Lab_Focus(object sender, EventArgs e)
            {
                if (TabsPrime.SelectedPage == ScatTab)
                {
                    c.Enabled = true;
                    c.labguide = true;
                    c.insertionguide = false;
                    Update_LabGuides();
                }
                else if (TabsPrime.SelectedPage == InsertionTab)
                {
                    c.Enabled = true;
                    c.labguide = false;
                    c.insertionguide = true;
                    Update_InsertionGuides();
                }
                else
                {
                    c.Enabled = false;
                    c.labguide = false;
                    c.insertionguide = false;
                }

                Rhino.RhinoDoc.ActiveDoc?.Views.Redraw();
            }
            private void LabGuideParametersChanged(object sender, EventArgs e)
            {
                Update_LabGuides();
            }

            private void Scat_Output_Changed(object sender, EventArgs e)
            {
                scatterscale = scatcolorlayout.Scale;

                if (SP != null) SP.SetColorScale(scatterscale);

                Update_Scattering_Graph(null, null);

                Rhino.RhinoDoc.ActiveDoc?.Views.Redraw();
            }

            private void Freq_Trackbar_Scroll(object sender, EventArgs e)
            {
                Freq_Feedback.Text = "Frequency Selection: " + Math.Min(Freq_Trackbar1.Value, Freq_Trackbar2.Value) + " to " + Math.Max(Freq_Trackbar1.Value, Freq_Trackbar2.Value) + " Hz.";
                Update_Scattering_Graph(null, null);
                Rhino.RhinoDoc.ActiveDoc?.Views.Redraw();
            }

            #region Helpers

            private async Task<bool> PrepareFvmGridAsync(FvmSignal signal, FvmMicrophone microphone, double maxFrequency, double durationMs, FvmGridType gridType, bool pml)
            {
                Rhino.RhinoDoc doc = Rhino.RhinoDoc.ActiveDoc;
                if (doc == null) return false;

                List<Rhino.DocObjects.RhinoObject> objects = RCPachTools.Get_Poly_Scene_Objects(doc);
                StringBuilder signature = new StringBuilder();
                signature.Append(doc.RuntimeSerialNumber).Append('|').Append(doc.ModelUnitSystem)
                    .Append('|').Append(doc.ModelAbsoluteTolerance.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                foreach (Rhino.DocObjects.RhinoObject obj in objects)
                {
                    signature.Append('|').Append(obj.Id).Append('|').Append(obj.Geometry.DataCRC(0))
                        .Append('|').Append(obj.Attributes.LayerIndex);
                    AppendUserStrings(obj.Geometry.GetUserStrings());
                }

                foreach (int layerIndex in objects.Select(obj => obj.Attributes.LayerIndex).Distinct())
                    AppendUserStrings(doc.Layers[layerIndex].GetUserStrings());

                void AppendUserStrings(System.Collections.Specialized.NameValueCollection values)
                {
                    signature.Append('|').Append(values.Count);
                    foreach (string key in values.AllKeys.OrderBy(key => key, StringComparer.Ordinal))
                        signature.Append('|').Append(key.Length).Append(':').Append(key)
                            .Append('|').Append(values[key]?.Length ?? -1).Append(':').Append(values[key]);
                }

                var settings = (Room: signature.ToString(), MaxFrequency: maxFrequency, Pml: pml,
                    Temperature: Medium.Temp_Celsius, Humidity: Medium.RelHumidity, Pressure: Medium.StaticPressure_hPa,
                    AttenuationMethod: Medium.Atten_Method.SelectedIndex, EdgeCorrection: Medium.Edge_Frequency);
                bool freefield = gridType == FvmGridType.Freefield;
                bool reuse = freefield && FDTD != null && freefieldGridSettings == settings;

                Polygon_Scene scene = null;
                if (!reuse)
                {
                    scene = RCPachTools.Get_Poly_Scene(objects, settings.Humidity, false, settings.Temperature,
                        settings.Pressure, settings.AttenuationMethod, settings.EdgeCorrection);
                    if (scene == null || !scene.Complete)
                    {
                        MessageBox.Show("The room model is not complete or could not be loaded.\nPlease verify your model geometry.",
                            "Invalid Room Model", MessageBoxButtons.OK);
                        return false;
                    }

                    if (!await FitSceneMaterialsAsync(scene, maxFrequency)) return false;
                }

                if (Running) Loop_Click(null, EventArgs.Empty);
                await playbackTask;
                if (Rhino.RhinoDoc.ActiveDoc?.RuntimeSerialNumber != doc.RuntimeSerialNumber) return false;

                if (reuse)
                    FDTD.ResetFreefieldRun(signal, microphone, durationMs);
                else
                    FDTD = new FvmModel(scene, ref signal, ref microphone, maxFrequency, durationMs, gridType, null, 0, 0, 0, pml);

                freefieldGridSettings = freefield ? settings : null;
                return true;
            }

            private static async Task<bool> FitSceneMaterialsAsync(Environment.Scene scene, double maxFrequency)
            {
                List<Environment.Material> fitMaterials;
                List<string> fitLayerNames;

                BuildUniqueSceneMaterials(scene, out fitMaterials, out fitLayerNames);

                if (fitMaterials.Count == 0) return true;
                Pach_Absorption_Filter_Fitter fitter = new Pach_Absorption_Filter_Fitter(fitMaterials, fitLayerNames);
                fitter.SetFitParameters(0, maxFrequency);

                await fitter.ShowAsync();
                if (fitter.Accepted) return true;

                MessageBox.Show("IIR filter fitting was not accepted.\nSimulation cancelled.", "Absorption Filter Fitting", MessageBoxButtons.OK);
                return false;
            }

            private static void BuildUniqueSceneMaterials(Environment.Scene scene, out List<Environment.Material> materials, out List<string> layerNames)
            {
                materials = new List<Environment.Material>();
                layerNames = new List<string>();

                if (scene == null || scene.AbsorptionValue == null) return;

                // AbsorptionData is a flat per-polygon list, but all polygons on the
                // same Rhino layer share the same Material *instance* (reference-equal).
                // We de-duplicate by reference and resolve the Rhino layer name by
                // walking the document objects in the same order the scene constructor does.

                Rhino.DocObjects.ObjectEnumeratorSettings settings = new Rhino.DocObjects.ObjectEnumeratorSettings();
                settings.DeletedObjects = false;
                settings.HiddenObjects = false;
                settings.LockedObjects = true;
                settings.NormalObjects = true;
                settings.VisibleFilter = true;
                settings.ObjectTypeFilter = Rhino.DocObjects.ObjectType.Brep | Rhino.DocObjects.ObjectType.Surface | Rhino.DocObjects.ObjectType.Extrusion;

                // Map: Material reference → Rhino layer full-path name
                Dictionary<Environment.Material, string> matToLayer = new Dictionary<Environment.Material, string>();

                // Walk scene polygons in parallel with Rhino objects to associate
                // each unique Material reference with its source layer name.
                int polyIndex = 0;
                foreach (Rhino.DocObjects.RhinoObject obj in Rhino.RhinoDoc.ActiveDoc.Objects.GetObjectList(settings))
                {
                    if (obj.ObjectType != Rhino.DocObjects.ObjectType.Brep && obj.ObjectType != Rhino.DocObjects.ObjectType.Surface && obj.ObjectType != Rhino.DocObjects.ObjectType.Extrusion)
                        continue;

                    int layerIndex = obj.Attributes.LayerIndex;
                    string layerName = (layerIndex >= 0 && layerIndex < Rhino.RhinoDoc.ActiveDoc.Layers.Count) ? Rhino.RhinoDoc.ActiveDoc.Layers[layerIndex].FullPath : $"Layer_{layerIndex}";

                    // Determine how many polygons this object contributes.
                    // For Breps: one brep face → one or more mesh polygons.
                    // We don't need the exact count — we just need to tag
                    // any Material we haven't seen yet with this layer name.
                    // Since all polygons from the same layer share the same
                    // Material reference, tagging on first encounter is enough.
                    if (polyIndex < scene.AbsorptionValue.Count)
                    {
                        Environment.Material mat = scene.AbsorptionValue[polyIndex];
                        if (mat != null && !matToLayer.ContainsKey(mat))
                        {
                            // Check if the object has per-object acoustics
                            bool hasObjectAcoustics = obj.Geometry.GetUserString("Acoustics_User") == "yes";
                            string displayName = hasObjectAcoustics ? $"{layerName} (Object Override: {obj.Name ?? obj.Id.ToString().Substring(0, 8)})" : layerName;
                            matToLayer[mat] = displayName;
                        }
                    }

                    // Advance polyIndex past this object's polygons.
                    // We scan forward while the material reference is the same.
                    if (polyIndex < scene.AbsorptionValue.Count)
                    {
                        Environment.Material objMat = scene.AbsorptionValue[polyIndex];
                        while (polyIndex < scene.AbsorptionValue.Count && ReferenceEquals(scene.AbsorptionValue[polyIndex], objMat))
                        {
                            polyIndex++;
                        }
                    }
                }

                // Now collect unique materials in scene order with resolved names.
                HashSet<Environment.Material> seen = new HashSet<Environment.Material>();
                for (int i = 0; i < scene.AbsorptionValue.Count; i++)
                {
                    Environment.Material mat = scene.AbsorptionValue[i];
                    if (mat == null) continue;
                    if (seen.Contains(mat)) continue;
                    seen.Add(mat);

                    string name;
                    if (!matToLayer.TryGetValue(mat, out name))
                    {
                        // Fallback: show octave-band absorption so user can identify it
                        double[] abs = mat.Coefficient_A_Broad();
                        name = abs != null ? $"Unknown Material (α: {string.Join(", ", abs.Select(a => a.ToString("F2")))})" : $"Unknown Material #{i}";
                    }

                    materials.Add(mat);
                    layerNames.Add(name);
                }
            }

            #endregion

            #region IPanel methods
            public void PanelShown(uint documentSerialNumber, ShowPanelReason reason)
            {
                // Called when the panel tab is made visible, in Mac Rhino this will happen
                // for a document panel when a new document becomes active, the previous
                // documents panel will get hidden and the new current panel will get shown.
            }

            public void PanelHidden(uint documentSerialNumber, ShowPanelReason reason)
            {
                // Called when the panel tab is hidden, in Mac Rhino this will happen
                // for a document panel when a new document becomes active, the previous
                // documents panel will get hidden and the new current panel will get shown.
            }

            public void PanelClosing(uint documentSerialNumber, bool onCloseDocument)
            {
                // Called when the document or panel container is closed/destroyed
            }
            #endregion IPanel methods
        }
    }
}
