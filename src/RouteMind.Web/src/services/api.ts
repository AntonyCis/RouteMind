import type { Vehicle, Driver, DeliveryOrder, RoutePlan, RouteStop } from '../types';
import {
  INITIAL_VEHICLES,
  INITIAL_DRIVERS,
  INITIAL_ORDERS
} from '../mockData';

const API_BASE_URL = '/api/v1';
export const DEFAULT_TENANT_ID = 'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11';

const getHeaders = () => ({
  'Content-Type': 'application/json',
  'X-Tenant-Id': DEFAULT_TENANT_ID
});

export const api = {
  // 1. Verificación de salud de la API
  async checkHealth(): Promise<{ isOnline: boolean; version?: string }> {
    try {
      const res = await fetch('/', { method: 'GET' });
      if (!res.ok) return { isOnline: false };
      const data = await res.json();
      return { isOnline: true, version: data.version || '1.0.0' };
    } catch {
      return { isOnline: false };
    }
  },

  // 2. Poblar base de datos inicial
  async seedDatabase(): Promise<boolean> {
    try {
      const res = await fetch(`${API_BASE_URL}/seed`, {
        method: 'POST',
        headers: getHeaders()
      });
      return res.ok;
    } catch (e) {
      console.warn('Backend offline, usando datos locales:', e);
      return false;
    }
  },

  // 3. Flota de Vehículos
  async getVehicles(): Promise<Vehicle[]> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/vehicles`, {
        method: 'GET',
        headers: getHeaders()
      });
      if (!res.ok) throw new Error('Error al obtener vehículos');
      const data = await res.json();
      return data.length > 0 ? data : INITIAL_VEHICLES;
    } catch {
      return INITIAL_VEHICLES;
    }
  },

  // 4. Conductores
  async getDrivers(): Promise<Driver[]> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/drivers`, {
        method: 'GET',
        headers: getHeaders()
      });
      if (!res.ok) throw new Error('Error al obtener conductores');
      const data = await res.json();
      return data.length > 0 ? data : INITIAL_DRIVERS;
    } catch {
      return INITIAL_DRIVERS;
    }
  },

  // 5. Pedidos de Entrega
  async getOrders(): Promise<DeliveryOrder[]> {
    try {
      const res = await fetch(`${API_BASE_URL}/orders`, {
        method: 'GET',
        headers: getHeaders()
      });
      if (!res.ok) throw new Error('Error al obtener pedidos');
      const data = await res.json();
      return data.length > 0 ? data : INITIAL_ORDERS;
    } catch {
      return INITIAL_ORDERS;
    }
  },

  // 6. Optimizar Ruta con .NET 11 (2-Opt TSP)
  async optimizeRoute(payload: {
    name: string;
    vehicleId: string;
    driverId: string;
    scheduledDateUtc: string;
    depotCoordinates: { latitude: number; longitude: number };
    orderIds: string[];
  }): Promise<RoutePlan | null> {
    try {
      const res = await fetch(`${API_BASE_URL}/routes/optimize`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify(payload)
      });
      if (!res.ok) {
        const error = await res.json();
        throw new Error(error.error || 'Error al optimizar la ruta');
      }
      return await res.json();
    } catch (err) {
      console.warn('API /routes/optimize falló o está offline. Ejecutando fallback local:', err);
      return null;
    }
  },

  // 7. Confirmar entrega en parada con Prueba PoD
  async completeStopDelivery(
    routeId: string,
    stopId: string,
    proof: { signatureUrl?: string; photoUrl?: string; notes?: string }
  ): Promise<RouteStop | null> {
    try {
      const res = await fetch(`${API_BASE_URL}/routes/${routeId}/stops/${stopId}/complete`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify(proof)
      });
      if (!res.ok) throw new Error('Error al confirmar entrega');
      return await res.json();
    } catch {
      return null;
    }
  },

  // 8. Generar URL prefirmada de AWS S3
  async getPresignedUploadUrl(fileName: string, contentType: string, folder = 'proofs') {
    try {
      const res = await fetch(`${API_BASE_URL}/storage/upload-url`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify({ fileName, contentType, folder })
      });
      if (!res.ok) throw new Error('Error al generar Presigned URL');
      return await res.json();
    } catch {
      return null;
    }
  }
};
