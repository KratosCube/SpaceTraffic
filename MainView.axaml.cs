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
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpaceTraffic;

public partial class MainView : UserControl
{
    // Maximální počet hodnot v grafu
    private const int MaxGraphPoints = 30;

    // Počet uplynulých simulačních dnů
    private int simulationDay = 0;

    // Historie skladu pro každou planetu
    private Dictionary<Planet, ObservableCollection<ObservablePoint>> history = new();

    // Jedna datová řada, ve které budeme přepínat hodnoty
    private LineSeries<ObservablePoint> warehouseSeries = new()
    {
        Name = "Sklad",
        Values = new ObservableCollection<ObservablePoint>(),
        LineSmoothness = 0,
        GeometrySize = 0,
    };

    public MainView()
    {
        InitializeComponent();
        CreateWarehouseChart();
    }

    public MainView(string scenario) : this()
    {
        DrawingPanel panel = new DrawingPanel(scenario);
        DrawingHost.Content = panel;

        // Vytvoříme prázdnou historii pro každou planetu
        foreach (Planet planet in panel.GetPlanets())
        {
            history[planet] = new ObservableCollection<ObservablePoint>();
        }

        // Po kliknutí na planetu přepneme data grafu
        panel.SelectedPlanetChanged += planet =>
        {
            if (planet == null)
            {
                WarehouseTitle.Text = "Vyber planetu";
                warehouseSeries.Values = new ObservableCollection<ObservablePoint>();
            }
            else
            {
                WarehouseTitle.Text = "Vývoj skladu – " + planet.Name;

                // Zobrazíme uloženou historii vybrané planety
                warehouseSeries.Values = history[planet];
            }
        };

        // Každý simulační den uložíme hodnoty všech planet
        panel.SimulationDayCompleted += date =>
        {
            simulationDay++;

            foreach (Planet planet in panel.GetPlanets())
            {
                var values = history[planet];

                // Přidáme novou hodnotu
                values.Add(new ObservablePoint(simulationDay, planet.Warehouse));

                // Ponecháme jen posledních 30 hodnot
                if (values.Count > MaxGraphPoints)
                {
                    values.RemoveAt(0);
                }
            }
        };
    }

    // Vytvoření grafu
    private void CreateWarehouseChart()
    {
        CartesianChart chart = new CartesianChart
        {
            Height = 300,

            Series = new ISeries[]
            {
                warehouseSeries
            },

            XAxes = new Axis[]
            {
                new Axis
                {
                    Name = "Den simulace",
                    MinStep = 1
                }
            },

            YAxes = new Axis[]
            {
                new Axis
                {
                    Name = "Jednotky ve skladu",
                    MinLimit = 0
                }
            }
        };

        ChartHost.Content = chart;
    }
}