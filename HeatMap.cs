using Avalonia;
using System;
using System.Collections.Generic;
using System.Text;

namespace SpaceTraffic
{
    public class HeatMap
    {
        // Počet políček v každé ose
        public const int Size = 100;

        // Počty průletů jednotlivými políčky
        public int[,] Counts = new int[Size, Size];

        // Rozsah vesmírné soustavy
        public double Radius;

        // Velikost jednoho políčka
        public double CellSize;

        public HeatMap(double radius)
        {
            Radius = radius;
            CellSize = radius * 2 / Size;
        }

        // Převod simulační souřadnice na index políčka
        private int GetIndex(double position)
        {
            int index = (int)((position + Radius) / CellSize);

            return Math.Clamp(index, 0, Size - 1);
        }

        // Zaznamenání místa odletu
        public void RecordDeparture(Point position)
        {
            int x = GetIndex(position.X);
            int y = GetIndex(position.Y);

            Counts[x, y]++;
        }

        // Zaznamenání pohybu lodi
        public void RecordMovement(Point start, Point end)
        {
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;

            // Místa, ve kterých loď protíná hranice mřížky
            List<double> cuts = new List<double> { 0, 1 };

            for (int i = 1; i < Size; i++)
            {
                double border = -Radius + i * CellSize;

                if (dx != 0)
                {
                    double t = (border - start.X) / dx;

                    if (t > 0 && t < 1)
                        cuts.Add(t);
                }

                if (dy != 0)
                {
                    double t = (border - start.Y) / dy;

                    if (t > 0 && t < 1)
                        cuts.Add(t);
                }
            }

            cuts.Sort();

            int lastX = GetIndex(start.X);
            int lastY = GetIndex(start.Y);

            // Projdeme všechna políčka na trase
            for (int i = 0; i < cuts.Count; i++)
            {
                double t = 1;

                if (i < cuts.Count - 1)
                {
                    if (cuts[i] == cuts[i + 1])
                        continue;

                    t = (cuts[i] + cuts[i + 1]) / 2;
                }

                int x = GetIndex(start.X + dx * t);
                int y = GetIndex(start.Y + dy * t);

                // Přičteme průlet pouze při vstupu do nového políčka
                if (x != lastX || y != lastY)
                {
                    Counts[x, y]++;

                    lastX = x;
                    lastY = y;
                }
            }
        }
    }
}
