using RouteMind.Domain.ValueObjects;

namespace RouteMind.Application.Modules.Routing.Services;

public record DeliveryTarget(
    Guid OrderId,
    Coordinates Location,
    double WeightKg,
    double VolumeM3
);

public record OptimizedSequenceResult(
    IReadOnlyList<DeliveryTarget> OrderedTargets,
    double TotalDistanceKm,
    double EstimatedDurationMinutes
);

public interface IRouteOptimizer
{
    OptimizedSequenceResult Optimize(Coordinates depot, IReadOnlyList<DeliveryTarget> targets);
}

public class NearestNeighbor2OptOptimizer : IRouteOptimizer
{
    private const double EarthRadiusKm = 6371.0;
    private const double AverageUrbanSpeedKmH = 25.0; // Velocidad promedio urbana
    private const double ServiceTimePerStopMinutes = 10.0; // Tiempo estimado por entrega

    public OptimizedSequenceResult Optimize(Coordinates depot, IReadOnlyList<DeliveryTarget> targets)
    {
        if (targets.Count == 0)
        {
            return new OptimizedSequenceResult(Array.Empty<DeliveryTarget>(), 0, 0);
        }

        if (targets.Count == 1)
        {
            var singleDist = CalculateDistanceKm(depot, targets[0].Location) * 2; // Ida y vuelta
            var duration = (singleDist / AverageUrbanSpeedKmH * 60) + ServiceTimePerStopMinutes;
            return new OptimizedSequenceResult(targets, Math.Round(singleDist, 2), Math.Round(duration, 0));
        }

        // 1. Paso Inicial: Heurística del Vecino Más Cercano (Nearest Neighbor)
        var unvisited = new List<DeliveryTarget>(targets);
        var ordered = new List<DeliveryTarget>(targets.Count);
        var current = depot;

        while (unvisited.Count > 0)
        {
            int nearestIndex = 0;
            double shortestDistance = double.MaxValue;

            for (int i = 0; i < unvisited.Count; i++)
            {
                var dist = CalculateDistanceKm(current, unvisited[i].Location);
                if (dist < shortestDistance)
                {
                    shortestDistance = dist;
                    nearestIndex = i;
                }
            }

            var next = unvisited[nearestIndex];
            ordered.Add(next);
            current = next.Location;
            unvisited.RemoveAt(nearestIndex);
        }

        // 2. Paso de Refinamiento: Algoritmo 2-Opt para desanudar cruces de ruta
        bool improved = true;
        int maxIterations = 50;
        int iteration = 0;

        while (improved && iteration < maxIterations)
        {
            improved = false;
            iteration++;

            for (int i = 0; i < ordered.Count - 1; i++)
            {
                for (int k = i + 1; k < ordered.Count; k++)
                {
                    var currentCost = CalculateSegmentCost(depot, ordered, i, k);
                    var reversed = ReverseSegment(ordered, i, k);
                    var newCost = CalculateSegmentCost(depot, reversed, i, k);

                    if (newCost < currentCost - 0.001) // Mejora significativa
                    {
                        ordered = reversed;
                        improved = true;
                        break;
                    }
                }

                if (improved) break;
            }
        }

        // 3. Calcular distancia total (Depot -> Parada 1 -> ... -> Parada N -> Depot)
        double totalDistance = CalculateDistanceKm(depot, ordered[0].Location);
        for (int i = 0; i < ordered.Count - 1; i++)
        {
            totalDistance += CalculateDistanceKm(ordered[i].Location, ordered[i + 1].Location);
        }
        totalDistance += CalculateDistanceKm(ordered[^1].Location, depot);

        // Duración: tiempo de viaje + tiempo de servicio en cada parada
        var travelTimeMinutes = (totalDistance / AverageUrbanSpeedKmH) * 60.0;
        var totalServiceMinutes = ordered.Count * ServiceTimePerStopMinutes;
        var totalDuration = travelTimeMinutes + totalServiceMinutes;

        return new OptimizedSequenceResult(
            ordered,
            Math.Round(totalDistance, 2),
            Math.Round(totalDuration, 0)
        );
    }

    public static double CalculateDistanceKm(Coordinates c1, Coordinates c2)
    {
        var dLat = DegreesToRadians(c2.Latitude - c1.Latitude);
        var dLon = DegreesToRadians(c2.Longitude - c1.Longitude);

        var lat1 = DegreesToRadians(c1.Latitude);
        var lat2 = DegreesToRadians(c2.Latitude);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * Math.Cos(lat1) * Math.Cos(lat2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return EarthRadiusKm * c;
    }

    private static double CalculateSegmentCost(Coordinates depot, List<DeliveryTarget> route, int i, int k)
    {
        var prevLocation = i == 0 ? depot : route[i - 1].Location;
        var nextLocation = k == route.Count - 1 ? depot : route[k + 1].Location;

        return CalculateDistanceKm(prevLocation, route[i].Location) +
               CalculateDistanceKm(route[k].Location, nextLocation);
    }

    private static List<DeliveryTarget> ReverseSegment(List<DeliveryTarget> route, int i, int k)
    {
        var result = new List<DeliveryTarget>(route);
        result.Reverse(i, k - i + 1);
        return result;
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
