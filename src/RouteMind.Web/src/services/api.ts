import type {
  Vehicle,
  Driver,
  DeliveryOrder,
  RoutePlan,
  RouteStop,
  AuthResponse,
  RegisterTenantPayload,
  LoginPayload,
  CreateOrderPayload,
  BulkCreateOrdersResponse,
  UpsertVehiclePayload,
  UpsertDriverPayload,
  DashboardMetrics
} from '../types';
import {
  INITIAL_VEHICLES,
  INITIAL_DRIVERS,
  INITIAL_ORDERS
} from '../mockData';

const API_ROOT = (import.meta.env.VITE_API_URL || '').replace(/\/$/, '');
const API_BASE_URL = `${API_ROOT}/api/v1`;
export const DEFAULT_TENANT_ID = 'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11';

// Gestión de sesión en localStorage
export const authStorage = {
  getToken: () => localStorage.getItem('routemind_token'),
  setSession: (auth: AuthResponse) => {
    localStorage.setItem('routemind_token', auth.accessToken);
    localStorage.setItem('routemind_tenant_id', auth.tenantId);
    localStorage.setItem('routemind_tenant_name', auth.tenantName);
    localStorage.setItem('routemind_user_name', auth.fullName);
    localStorage.setItem('routemind_user_email', auth.userEmail);
    localStorage.setItem('routemind_user_role', auth.role);
  },
  clearSession: () => {
    localStorage.removeItem('routemind_token');
    localStorage.removeItem('routemind_tenant_id');
    localStorage.removeItem('routemind_tenant_name');
    localStorage.removeItem('routemind_user_name');
    localStorage.removeItem('routemind_user_email');
    localStorage.removeItem('routemind_user_role');
  },
  getActiveTenantId: () => localStorage.getItem('routemind_tenant_id') || DEFAULT_TENANT_ID,
  getActiveTenantName: () => localStorage.getItem('routemind_tenant_name') || 'Logística Express SAC',
  getActiveUserName: () => localStorage.getItem('routemind_user_name') || 'Admin Demo',
  isAuthenticated: () => Boolean(localStorage.getItem('routemind_token'))
};

const getHeaders = () => {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    'X-Tenant-Id': authStorage.getActiveTenantId()
  };

  const token = authStorage.getToken();
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  return headers;
};

export const api = {
  // 1. Autenticación & Registro de Tenants
  async registerTenant(payload: RegisterTenantPayload): Promise<{ success: boolean; data?: AuthResponse; error?: string }> {
    try {
      const res = await fetch(`${API_BASE_URL}/auth/register-tenant`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });

      const data = await res.json();
      if (!res.ok) {
        const errorMsg = data.error || (data.errors ? Object.values(data.errors).flat().join(', ') : 'Error en el registro');
        return { success: false, error: errorMsg };
      }

      authStorage.setSession(data);
      return { success: true, data };
    } catch (err: any) {
      return { success: false, error: err.message || 'Error de conexión con el servidor' };
    }
  },

  async login(payload: LoginPayload): Promise<{ success: boolean; data?: AuthResponse; error?: string }> {
    try {
      const res = await fetch(`${API_BASE_URL}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });

      const data = await res.json();
      if (!res.ok) {
        return { success: false, error: data.error || 'Credenciales incorrectas' };
      }

      authStorage.setSession(data);
      return { success: true, data };
    } catch (err: any) {
      return { success: false, error: err.message || 'Error de conexión con el servidor' };
    }
  },

  // 2. Verificación de salud de la API
  async checkHealth(): Promise<{ isOnline: boolean; version?: string }> {
    try {
      const res = await fetch(`${API_ROOT}/health`, { method: 'GET' });
      if (!res.ok) return { isOnline: false };
      return { isOnline: true, version: '1.0.0' };
    } catch {
      return { isOnline: false };
    }
  },

  // 3. Poblar base de datos inicial
  async seedDatabase(): Promise<boolean> {
    try {
      const res = await fetch(`${API_BASE_URL}/seed`, {
        method: 'POST',
        headers: getHeaders()
      });
      return res.ok;
    } catch {
      return false;
    }
  },

  // 4. Flota de Vehículos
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

  async createVehicle(payload: UpsertVehiclePayload): Promise<{
    success: boolean;
    data?: Vehicle;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/vehicles`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) {
        const msg = data.error || (data.errors ? Object.values(data.errors).flat().join(', ') : 'Error al crear vehículo');
        return { success: false, error: msg };
      }
      return { success: true, data };
    } catch {
      return {
        success: true,
        isOfflineFallback: true,
        data: {
          id: `v-${Date.now()}`,
          plateNumber: payload.plateNumber.toUpperCase().trim(),
          model: payload.model.trim(),
          maxWeightKg: payload.maxWeightKg,
          maxVolumeM3: payload.maxVolumeM3,
          status: 'Available'
        }
      };
    }
  },

  async updateVehicle(id: string, payload: UpsertVehiclePayload): Promise<{
    success: boolean;
    data?: Vehicle;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/vehicles/${id}`, {
        method: 'PUT',
        headers: getHeaders(),
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) {
        const msg = data.error || (data.errors ? Object.values(data.errors).flat().join(', ') : 'Error al actualizar vehículo');
        return { success: false, error: msg };
      }
      return { success: true, data };
    } catch {
      return { success: true, isOfflineFallback: true };
    }
  },

  async updateVehicleStatus(id: string, status: Vehicle['status']): Promise<{
    success: boolean;
    data?: Vehicle;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/vehicles/${id}/status`, {
        method: 'PATCH',
        headers: getHeaders(),
        body: JSON.stringify({ status })
      });
      const data = await res.json();
      if (!res.ok) {
        return { success: false, error: data.error || 'Error al actualizar estado del vehículo' };
      }
      return { success: true, data };
    } catch {
      return { success: true, isOfflineFallback: true };
    }
  },

  async deleteVehicle(id: string): Promise<{ success: boolean; error?: string; isOfflineFallback?: boolean }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/vehicles/${id}`, {
        method: 'DELETE',
        headers: getHeaders()
      });
      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        return { success: false, error: data.error || 'Error al eliminar vehículo' };
      }
      return { success: true };
    } catch {
      return { success: true, isOfflineFallback: true };
    }
  },

  // 5. Conductores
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

  async createDriver(payload: UpsertDriverPayload): Promise<{
    success: boolean;
    data?: Driver;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/drivers`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) {
        const msg = data.error || (data.errors ? Object.values(data.errors).flat().join(', ') : 'Error al registrar conductor');
        return { success: false, error: msg };
      }
      return { success: true, data };
    } catch {
      return {
        success: true,
        isOfflineFallback: true,
        data: {
          id: `d-${Date.now()}`,
          firstName: payload.firstName.trim(),
          lastName: payload.lastName.trim(),
          phone: payload.phone.trim(),
          licenseNumber: payload.licenseNumber.trim(),
          status: 'Available'
        }
      };
    }
  },

  async updateDriver(id: string, payload: UpsertDriverPayload): Promise<{
    success: boolean;
    data?: Driver;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/drivers/${id}`, {
        method: 'PUT',
        headers: getHeaders(),
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) {
        const msg = data.error || (data.errors ? Object.values(data.errors).flat().join(', ') : 'Error al actualizar conductor');
        return { success: false, error: msg };
      }
      return { success: true, data };
    } catch {
      return { success: true, isOfflineFallback: true };
    }
  },

  async updateDriverStatus(id: string, status: Driver['status']): Promise<{
    success: boolean;
    data?: Driver;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/drivers/${id}/status`, {
        method: 'PATCH',
        headers: getHeaders(),
        body: JSON.stringify({ status })
      });
      const data = await res.json();
      if (!res.ok) {
        return { success: false, error: data.error || 'Error al actualizar estado del conductor' };
      }
      return { success: true, data };
    } catch {
      return { success: true, isOfflineFallback: true };
    }
  },

  async deleteDriver(id: string): Promise<{ success: boolean; error?: string; isOfflineFallback?: boolean }> {
    try {
      const res = await fetch(`${API_BASE_URL}/fleet/drivers/${id}`, {
        method: 'DELETE',
        headers: getHeaders()
      });
      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        return { success: false, error: data.error || 'Error al eliminar conductor' };
      }
      return { success: true };
    } catch {
      return { success: true, isOfflineFallback: true };
    }
  },

  // 6. Pedidos de Entrega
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

  async bulkCreateOrders(orders: CreateOrderPayload[]): Promise<{
    success: boolean;
    data?: BulkCreateOrdersResponse;
    error?: string;
    isOfflineFallback?: boolean;
  }> {
    try {
      const res = await fetch(`${API_BASE_URL}/orders/bulk`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify({ orders })
      });

      const data = await res.json();
      if (!res.ok) {
        return { success: false, error: data.error || 'Error en la carga masiva de pedidos' };
      }

      return { success: true, data };
    } catch {
      return {
        success: true,
        isOfflineFallback: true,
        data: {
          totalReceived: orders.length,
          totalImported: orders.length,
          totalFailed: 0,
          errors: []
        }
      };
    }
  },

  // 7. Optimizar Ruta con .NET 11 (2-Opt TSP)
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

  // 8. Confirmar entrega en parada con Prueba PoD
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

  // 9. Historial y Seguimiento de Rutas
  async getRoutes(filters?: { status?: string; driverId?: string; vehicleId?: string }): Promise<RoutePlan[] | null> {
    try {
      const params = new URLSearchParams();
      if (filters?.status) params.append('status', filters.status);
      if (filters?.driverId) params.append('driverId', filters.driverId);
      if (filters?.vehicleId) params.append('vehicleId', filters.vehicleId);

      const query = params.toString();
      const url = query ? `${API_BASE_URL}/routes?${query}` : `${API_BASE_URL}/routes`;

      const res = await fetch(url, {
        method: 'GET',
        headers: getHeaders()
      });
      if (!res.ok) throw new Error('Error al obtener rutas');
      return await res.json();
    } catch {
      return null;
    }
  },

  async updateRouteStatus(routeId: string, status: RoutePlan['status']): Promise<RoutePlan | null> {
    try {
      const res = await fetch(`${API_BASE_URL}/routes/${routeId}/status`, {
        method: 'PATCH',
        headers: getHeaders(),
        body: JSON.stringify({ status })
      });
      if (!res.ok) throw new Error('Error al actualizar estado de la ruta');
      return await res.json();
    } catch {
      return null;
    }
  },

  // 10. Métricas y Reportes
  async getAnalyticsOverview(fromUtc?: string, toUtc?: string): Promise<DashboardMetrics | null> {
    try {
      const params = new URLSearchParams();
      if (fromUtc) params.append('fromUtc', fromUtc);
      if (toUtc) params.append('toUtc', toUtc);

      const query = params.toString();
      const url = query ? `${API_BASE_URL}/analytics/overview?${query}` : `${API_BASE_URL}/analytics/overview`;

      const res = await fetch(url, {
        method: 'GET',
        headers: getHeaders()
      });
      if (!res.ok) throw new Error('Error al obtener métricas');
      return await res.json();
    } catch {
      return null;
    }
  }
};
