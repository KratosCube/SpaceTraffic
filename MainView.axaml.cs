
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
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

    // Planeta, jejíž informace právě zobrazujeme
    private Planet? selectedPlanet;

    private Ship? selectedShip;

    // Historie skladu pro každou planetu
    private Dictionary<Planet, ObservableCollection<ObservablePoint>> history = new();

    // Jedna datová řada, ve které přepínáme hodnoty
    private LineSeries<ObservablePoint> warehouseSeries = new()
    {
        Name = "Sklad",
        Values = new ObservableCollection<ObservablePoint>(),
        LineSmoothness = 0,
        GeometrySize = 0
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

        SpeedHalf.Click += (sender, e) =>
        {
            panel.SetSpeed(0.5);
            SpeedText.Text = "Rychlost simulace: 0,5×";
        };

        SpeedOne.Click += (sender, e) =>
        {
            panel.SetSpeed(1);
            SpeedText.Text = "Rychlost simulace: 1×";
        };

        SpeedTwo.Click += (sender, e) =>
        {
            panel.SetSpeed(2);
            SpeedText.Text = "Rychlost simulace: 2×";
        };

        SpeedFive.Click += (sender, e) =>
        {
            panel.SetSpeed(5);
            SpeedText.Text = "Rychlost simulace: 5×";
        };

        SpeedTwenty.Click += (sender, e) =>
        {
            panel.SetSpeed(20);
            SpeedText.Text = "Rychlost simulace: 20×";
        };

        PauseButton.Click += (sender, e) =>
        {
            bool paused = panel.TogglePause();

            if (paused)
            {
                PauseButton.Content = "Pokračovat";
            }
            else
            {
                PauseButton.Content = "Pozastavit";
            }
        };

        Focusable = true;
        Loaded += (_, _) => Focus();

        // Ovládání heatmapy klávesou M
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.M)
            {
                bool visible = panel.ToggleHeatMap();

                HeatMapLegend.IsVisible = visible;

                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);


        // Vytvoříme prázdnou historii pro každou planetu
        foreach (Planet planet in panel.GetPlanets())
        {
            history[planet] = new ObservableCollection<ObservablePoint>();
        }

        // Po kliknutí na planetu přepneme data grafu
        panel.SelectedPlanetChanged += planet =>
        {
            // NOVÉ: Zapamatujeme si vybranou planetu
            selectedPlanet = planet;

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

            // NOVÉ: Aktualizujeme seznam lodí vybrané planety
            UpdateDockedShips(panel);
            UpdateShipInfo();

        };
        panel.SelectedShipChanged += ship =>
        {
            selectedShip = ship;
            UpdateShipInfo();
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

            // NOVÉ: Obnovíme seznam lodí po každém simulačním dni
            UpdateDockedShips(panel);
            UpdateShipInfo();
        };
    }

    // Vytvoří seznam lodí zakotvených na vybrané planetě
    private void UpdateDockedShips(DrawingPanel panel)
    {
        // Smažeme starý obsah seznamu
        DockedShipsPanel.Children.Clear();

        // Pokud není vybraná planeta, nic nezobrazujeme
        if (selectedPlanet == null)
            return;

        // Získáme lodě zakotvené na vybrané planetě
        List<Ship> dockedShips = panel.GetDockedShips(selectedPlanet);

        // Pokud na planetě není žádná loď
        if (dockedShips.Count == 0)
        {
            DockedShipsPanel.Children.Add(new TextBlock
            {
                Text = "Žádné zakotvené lodě"
            });

            return;
        }

        // Pro každou zakotvenou loď vytvoříme tlačítko
        foreach (Ship ship in dockedShips)
        {
            Button button = new Button
            {
                Content = ship.Name
                    + " | " + ship.State
                    + " | " + ship.Load + "/" + ship.Capacity
            };

            // Kliknutím na tlačítko vybereme loď
            button.Click += (sender, e) =>
            {
                panel.SelectShip(ship);
            };

            // Přidáme tlačítko do pravého panelu
            DockedShipsPanel.Children.Add(button);
        }
    }


    private void UpdateShipInfo()
    {
        // Pokud není vybraná žádná loď
        if (selectedShip == null)
        {
            ShipDetails.IsVisible = false;
            PlanetDetails.IsVisible = true;
            return;
        }

        // Informace o lodi zobrazíme
        ShipDetails.IsVisible = true;

        // Graf necháme viditelný jen při výběru planety
        PlanetDetails.IsVisible = selectedPlanet != null;

        string route;

        // Loď právě letí
        if (selectedShip.State == "Flying" && selectedShip.Target != null)
        {
            route = selectedShip.DeparturePlanet
                  + " → "
                  + selectedShip.Target.Name;


        }
        // Loď je zakotvená
        else if (selectedShip.DockedAt != null)
        {
            route = "Kotví na: " + selectedShip.DockedAt.Name;
        }
        else
        {
            route = "Trasa není určena";
        }

        string state = selectedShip.State == "Flying"
            ? "Letí"
            : selectedShip.State;

        ShipInfoText.Text =
            "Název: " + selectedShip.Name + "\n" +
            "Trasa: " + route + "\n" +
            "Náklad: " + selectedShip.Load + "/" + selectedShip.Capacity + "\n" +
            "Stav: " + state;

        if (selectedShip.State == "Flying")
        {
            ShipInfoText.Text +=
                "\nETA: " + selectedShip.ArrivalDate.ToString("dd.MM.yyyy");
        }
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
