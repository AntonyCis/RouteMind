import React, { useEffect, useRef } from 'react';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import type { RouteStop } from '../types';
import { DEPOT_COORDINATES } from '../mockData';

interface MapComponentProps {
  stops: RouteStop[];
  activeStopId?: string;
  onSelectStop?: (stop: RouteStop) => void;
}

export const MapComponent: React.FC<MapComponentProps> = ({ stops, activeStopId, onSelectStop }) => {
  const mapContainerRef = useRef<HTMLDivElement | null>(null);
  const mapInstanceRef = useRef<L.Map | null>(null);
  const layerGroupRef = useRef<L.LayerGroup | null>(null);

  useEffect(() => {
    if (!mapContainerRef.current || mapInstanceRef.current) return;

    // Inicializar mapa centrado en el Depósito
    const map = L.map(mapContainerRef.current).setView(
      [DEPOT_COORDINATES.latitude, DEPOT_COORDINATES.longitude],
      12
    );

    // Tiles libres de OpenStreetMap (Costo $0)
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      maxZoom: 19
    }).addTo(map);

    const layerGroup = L.layerGroup().addTo(map);
    layerGroupRef.current = layerGroup;
    mapInstanceRef.current = map;

    return () => {
      map.remove();
      mapInstanceRef.current = null;
    };
  }, []);

  useEffect(() => {
    const map = mapInstanceRef.current;
    const layerGroup = layerGroupRef.current;
    if (!map || !layerGroup) return;

    layerGroup.clearLayers();

    const allLatLngs: L.LatLngExpression[] = [];

    // 1. Marcador del Almacén / Depósito Central
    const depotLatLng: [number, number] = [DEPOT_COORDINATES.latitude, DEPOT_COORDINATES.longitude];
    allLatLngs.push(depotLatLng);

    const depotIcon = L.divIcon({
      className: 'custom-depot-icon',
      html: `
        <div style="background-color: #0284c7; color: white; border-radius: 50%; width: 34px; height: 34px; display: flex; align-items: center; justify-content: center; box-shadow: 0 4px 10px rgba(0,0,0,0.3); border: 2px solid white; font-weight: bold; font-size: 16px;">
          🏢
        </div>
      `,
      iconSize: [34, 34],
      iconAnchor: [17, 17]
    });

    L.marker(depotLatLng, { icon: depotIcon })
      .addTo(layerGroup)
      .bindPopup(`<b>${DEPOT_COORDINATES.name}</b><br/>Punto de partida y retorno`);

    // 2. Marcadores de las paradas ordenadas
    const routeLatLngs: [number, number][] = [depotLatLng];

    stops.forEach((stop) => {
      const stopLatLng: [number, number] = [stop.latitude, stop.longitude];
      allLatLngs.push(stopLatLng);
      routeLatLngs.push(stopLatLng);

      const isDelivered = stop.status === 'Delivered';
      const isActive = stop.id === activeStopId;

      const bgColor = isDelivered ? '#10b981' : isActive ? '#f59e0b' : '#3b82f6';

      const stopIcon = L.divIcon({
        className: 'custom-stop-icon',
        html: `
          <div style="background-color: ${bgColor}; color: white; border-radius: 50%; width: 28px; height: 28px; display: flex; align-items: center; justify-content: center; box-shadow: 0 3px 8px rgba(0,0,0,0.25); border: 2px solid white; font-weight: bold; font-size: 13px;">
            ${isDelivered ? '✓' : stop.sequence}
          </div>
        `,
        iconSize: [28, 28],
        iconAnchor: [14, 14]
      });

      const marker = L.marker(stopLatLng, { icon: stopIcon }).addTo(layerGroup);

      const customer = stop.order?.customerName || stop.customerName || `Parada #${stop.sequence}`;
      const address = stop.order?.deliveryAddress || stop.deliveryAddress || '';
      const statusBadge = isDelivered
        ? '<span style="color:#10b981;font-weight:bold;">Entregado</span>'
        : '<span style="color:#3b82f6;font-weight:bold;">Pendiente</span>';

      marker.bindPopup(`
        <div style="min-width: 170px;">
          <div style="font-size:11px;color:#6b7280;">Parada #${stop.sequence}</div>
          <strong style="font-size:13px;color:#111827;">${customer}</strong>
          <div style="font-size:11px;color:#4b5563;margin-top:2px;">${address}</div>
          <div style="margin-top:6px;font-size:11px;">Estado: ${statusBadge}</div>
        </div>
      `);

      if (onSelectStop) {
        marker.on('click', () => onSelectStop(stop));
      }
    });

    // 3. Trazar Polilínea de la ruta (Depot -> Paradas -> Depot)
    if (stops.length > 0) {
      routeLatLngs.push(depotLatLng); // Retorno al almacén

      L.polyline(routeLatLngs, {
        color: '#2563eb',
        weight: 4,
        opacity: 0.8,
        dashArray: '8, 8',
        lineJoin: 'round'
      }).addTo(layerGroup);
    }

    // Auto-ajustar vista para abarcar todos los puntos
    if (allLatLngs.length > 1) {
      map.fitBounds(L.latLngBounds(allLatLngs), { padding: [40, 40] });
    }
  }, [stops, activeStopId, onSelectStop]);

  return <div ref={mapContainerRef} style={{ width: '100%', height: '100%', minHeight: '400px' }} />;
};
