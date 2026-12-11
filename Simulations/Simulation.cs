using Avalonia;
using SpaceTraffic.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;

namespace SpaceTraffic.Simulations
{
    public class Simulation
    {
        private readonly List<Planet> planets;
        private readonly List<Ship> ships;
        private readonly List<Destination> destinations;
        public event Action<DateTime>? SimulationDayCompleted;
        public DateTime CurrentDate { get; private set; } = new DateTime(2126, 9, 21);
        private double daysAccumulated = 0.0;
        public event Action<Point>? ShipDeparted;

        public event Action<Point, Point>? ShipMoved;
        public Simulation(
            List<Planet> planets,
            List<Ship> ships,
            List<Destination> destinations)
        {
            this.planets = planets;
            this.ships = ships;
            this.destinations = destinations;
        }

        //Simulace generovaní do skladů
        public void SimulateDay()
        {
            // Přidání jednoho dne k aktuálnímu datu
            CurrentDate = CurrentDate.AddDays(1);
            foreach (Planet planet in planets)
            {

                // Generování nákladu do skladu planety, pokud není plný
                if (planet.Warehouse < planet.WarehouseMax)
                {
                    int generatedLoad = Random.Shared.Next(planet.ProdMin, planet.ProdMax + 1);

                    if (planet.WarehouseMax - planet.Warehouse < generatedLoad)
                        planet.Warehouse = planet.WarehouseMax;
                    else
                        planet.Warehouse += generatedLoad;
                }

                // Debug.WriteLine($"{planet.Name}: {planet.Warehouse}");
            }
            // Rozlišení stavu každé lodi a provedení příslušné akce
            foreach (Ship ship in ships)
            {
                ship.JustDocked = false;
                ship.RemainingTransfer = ship.TransferSpeed;
                if (ship.State == "ReadyToDepart")
                {
                    DepartShip(ship);
                }
                else if (ship.State == "Loading")
                {
                    LoadShip(ship);
                }
                else if (ship.State == "Flying")
                {
                    MoveShip(ship);
                }
                else if (ship.State == "Unloading")
                {
                    UnloadShip(ship);
                }
                
            }            
            SimulationDayCompleted?.Invoke(CurrentDate);
            //Debug.WriteLine("--------------------");

        }
        // Metoda pro simulaci všech zbývajících dní najednou
        public void Update(double daysElapsed)
        {
            daysAccumulated += daysElapsed;

            while (daysAccumulated >= 1.0)
            {
                daysAccumulated -= 1.0;
                SimulateDay();
            }
        }

        public double GetDayProgress()
        {
            return daysAccumulated;
        }

        // Metoda pro naložení nákladu na loď
        private void LoadShip(Ship ship)
        {
            if (ship.State != "Loading")
                return;
            if (ship.DockedAt == null)
                return;

            Planet planet = ship.DockedAt;

            // Výpočet množství nákladu, které lze naložit na loď
            int load = Math.Min(
                ship.Capacity - ship.Load,
                Math.Min(ship.RemainingTransfer, planet.Warehouse));


            // Výpočet maximálního množství nákladu, které lze naložit na loď podle strategie
            int possibleLoad = Math.Min(ship.Capacity - ship.Load, ship.RemainingTransfer);

            // Přičtení do nákladu lodi
            ship.Load += load;

            // Odečtení ze skladu planety
            planet.Warehouse -= load;
            Debug.WriteLine($"Ship {ship.Name} loaded {load} units from {planet.Name}. Ship load: {ship.Load}, Planet warehouse: {planet.Warehouse}");

            // Kontrola strategie lodi a případné změny stavu
            switch (ship.Strategy)
            {
                case "FULL":
                    if (ship.Load == ship.Capacity)
                        ship.State = "ReadyToDepart";
                    break;

                case "IMMEDIATE":
                    if (ship.Load > 0 && (ship.Load == ship.Capacity || (ship.Load > 0 && planet.Warehouse < possibleLoad)))
                        ship.State = "ReadyToDepart";
                    break;

                case "MAX_LOADTIME":
                    if (ship.Load > 0 && (ship.Load == ship.Capacity || ship.LoadTime == ship.MaxLoadTime))
                    {
                        ship.State = "ReadyToDepart";
                        ship.LoadTime = 0;
                    }
                    else
                    {
                        ship.LoadTime++;
                    }
                    break;

                default:
                    Debug.WriteLine($"Unknown strategy {ship.Strategy} for ship {ship.Name}");
                    break;
            }
        }


        // Metoda pro vyložení nákladu z lodi
        private void UnloadShip(Ship ship)
        {
            if (ship.State != "Unloading")
                return;
            if (ship.DockedAt == null)
                return;

            // Výpočet množství nákladu, které lze vyložit z lodi
            int unload = Math.Min(ship.Load, ship.TransferSpeed);

            
            ship.RemainingTransfer = ship.TransferSpeed - unload;

            ship.Load -= unload;

            // Nastavení stavu lodi na "Loading" po vyložení nákladu
            if (ship.Load == 0)
            {
                
                ship.State = "Loading";
                if (ship.RemainingTransfer > 0)
                {
                    LoadShip(ship);
                }
            }
                
        }


        // Metoda pro výběr cílové destinace pro loď
        private Destination? SelectDestination(Ship ship)
        {
            if (ship.DockedAt == null)
                return null;

            // Filtrace destinací podle aktuální planety (source), kde je loď zakotvena
            List<Destination> possibleDestinations =
                destinations.Where(d => d.Source == ship.DockedAt.Name).ToList();

            int randomValue = Random.Shared.Next(0, 100);
            int propabilitySum = 0;
            Destination? selectedDestination = null;

            // Výběr destinace na základě náhodného čísla a pravděpodobností
            for (int i = 0; i < possibleDestinations.Count; i++)
            {
                propabilitySum += possibleDestinations[i].Probability;
                if (randomValue < propabilitySum)
                {
                    selectedDestination = possibleDestinations[i];
                    break;
                }
            }
            return selectedDestination;

        }
        // Najde budoucí místo setkání lodi s planetou
        private bool PlanFlight(Ship ship, Planet targetPlanet,
                                Point startPosition, double elapsed)
        {
            if (ship.Speed <= 0)
                return false;

            for (int day = 1; day <= 10000; day++)
            {
                // Budoucí pozice cílové planety
                Point futurePosition = targetPlanet.GetPosition(elapsed + day);

                // Vzdálenost od místa odletu
                double dx = futurePosition.X - startPosition.X;
                double dy = futurePosition.Y - startPosition.Y;

                double distance = Math.Sqrt(dx * dx + dy * dy);

                // Jak daleko může loď za daný počet dní doletět
                double maxDistance = ship.Speed * day;

                // Pokud loď stihne doletět na budoucí pozici
                if (distance <= maxDistance)
                {
                    ship.DeparturePosition = startPosition;
                    ship.ArrivalPosition = futurePosition;
                    ship.FlightDaysRemaining = day;

                    return true;
                }
                ship.ArrivalDate = CurrentDate.AddDays(day);
            }

            // Místo setkání se nepodařilo najít
            return false;
        }
        // Metoda pro odlet lodi z planety a nastaveníjejího cíle
        private void DepartShip(Ship ship)
        {
            if (ship.DockedAt == null)
                return;
            // Výběr cílové destinace pro loď
            Destination? destination = SelectDestination(ship);
            if (destination == null)
                return;

            Planet? targetPlanet = planets.Find(p => p.Name == destination.Target);
            if (targetPlanet == null)
                return;
            double elapsed =
                (CurrentDate - new DateTime(2126, 9, 21)).TotalDays;

            // Pozice místa odletu
            Point startPosition = ship.DockedAt.GetPosition(elapsed);

            // Naplánujeme let
            if (!PlanFlight(ship, targetPlanet, startPosition, elapsed))
                return;

            // Nastavení cíle a počáteční pozice
            ship.Target = targetPlanet;
            ship.Position = startPosition;
            ship.PreviousPosition = startPosition;

            // Zapamatujeme si název planety odletu
            ship.DeparturePlanet = ship.DockedAt.Name;

            // Loď opouští planetu
            ship.DockedAt = null;
            ship.State = "Flying";

            ShipDeparted?.Invoke(ship.Position);
            // První krok pohybu
            MoveShip(ship);

        }

        // Metoda pro pohyb lodi směrem k cílové planetě
        // Pohyb lodi směrem k vypočítanému místu setkání
        private void MoveShip(Ship ship)
        {
            if (ship.State != "Flying" || ship.Target == null)
                return;

            if (ship.FlightDaysRemaining <= 0)
                return;

            // Zapamatujeme si předchozí pozici pro interpolaci
            ship.PreviousPosition = ship.Position;

            double dx = ship.ArrivalPosition.X - ship.Position.X;
            double dy = ship.ArrivalPosition.Y - ship.Position.Y;

            // Posun lodi za jeden simulační krok
            double newX = ship.Position.X + dx / ship.FlightDaysRemaining;
            double newY = ship.Position.Y + dy / ship.FlightDaysRemaining;

            ship.Position = new Point(newX, newY);

            // Jeden krok letu jsme dokončili
            ship.FlightDaysRemaining--;

            // Kontrola příletu
            if (ship.FlightDaysRemaining == 0)
            {
                ship.Position = ship.ArrivalPosition;

                ship.DockedAt = ship.Target;
                ship.Target = null;

                ship.State = "Unloading";
                ship.LoadTime = 0;
                ship.JustDocked = true;
            }
            ShipMoved?.Invoke(ship.PreviousPosition, ship.Position);
        }
    }
}
