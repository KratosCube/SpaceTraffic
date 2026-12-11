using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Avalonia;
using SpaceTraffic.Models;
using System;
using System.Collections.ObjectModel;

namespace SpaceTraffic;

public partial class MainView : UserControl
{
    private Planet? selectedPlanet;
    private DateTime selectionDate;

    private readonly ObservableCollection<ObservablePoint> warehouseHistory = new();

    public MainView()
    {
        InitializeComponent();
        CreateWarehouseChart();
    }

    public MainView(string scenario)
        : this()
    {
        DrawingPanel panel = new DrawingPanel(scenario);
        DrawingHost.Content = panel;

        // Při výběru planety začneme nový graf
        panel.SelectedPlanetChanged += planet =>
        {
            selectedPlanet = planet;
            selectionDate = panel.CurrentDate;

            warehouseHistory.Clear();

            WarehouseTitle.Text =
                planet == null ? "Vyber planetu" : $"Vývoj skladu – {planet.Name}";

            if (planet != null)
            {
                // Počáteční hodnota skladu při výběru planety
                warehouseHistory.Add(new ObservablePoint(0, planet.Warehouse));
            }
        };

        // Po každém simulačním dni přidáme hodnotu do grafu
        panel.SimulationDayCompleted += date =>
        {
            if (selectedPlanet == null)
                return;

            double day = (date - selectionDate).TotalDays;

            warehouseHistory.Add(new ObservablePoint(day, selectedPlanet.Warehouse));
            
        };
    }

    private void CreateWarehouseChart()
    {
        CartesianChart chart = new CartesianChart
        {
            Height = 300,

            Series = new ISeries[]
            {
                new LineSeries<ObservablePoint>
                {
                    Name = "Sklad",
                    Values = warehouseHistory,
                    LineSmoothness = 0,
                },
            },

            XAxes = new Axis[]
            {
                new Axis { Name = "Dny od výběru", MinStep = 1 },
            },

            YAxes = new Axis[]
            {
                new Axis { Name = "Jednotky ve skladu", MinLimit = 0 },
            },
        };

        ChartHost.Content = chart;
    }
}