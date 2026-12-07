export interface Coordinates {
  latitude: number;
  longitude: number;
}

export interface Vehicle {
  id: string;
  plateNumber: string;
  model: string;
  maxWeightKg: number;
  maxVolumeM3: number;
  status: 'Available' | 'InRoute' | 'Maintenance' | 'Inactive';
}

export interface Driver {
  id: string;
  firstName: string;
  lastName: string;
  phone: string;
  licenseNumber: string;
  status: 'Available' | 'OnDuty' | 'OnBreak' | 'OffDuty';
}

export interface DeliveryOrder {
  id: string;
  orderCode: string;
  customerName: string;
  customerPhone: string;
  deliveryAddress: string;
  latitude: number;
  longitude: number;
  weightKg: number;
  volumeM3: number;
  status: 'Pending' | 'Assigned' | 'InTransit' | 'Delivered' | 'Failed';
}

export interface RouteStop {
  id: string;
  deliveryOrderId: string;
  sequence: number;
  latitude: number;
  longitude: number;
  status: 'Pending' | 'Delivered' | 'Failed';
  order?: DeliveryOrder;
  signatureUrl?: string;
  photoUrl?: string;
  notes?: string;
  orderCode?: string;
  customerName?: string;
  deliveryAddress?: string;
}

export interface RoutePlan {
  id: string;
  name: string;
  vehicleId: string;
  driverId: string;
  scheduledDateUtc: string;
  status: 'Draft' | 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
  totalEstimatedDistanceKm: number;
  totalEstimatedDurationMinutes: number;
  stops: RouteStop[];
  createdAtUtc?: string;
  vehiclePlate?: string;
  driverName?: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  userId: string;
  userEmail: string;
  fullName: string;
  role: string;
}

export interface RegisterTenantPayload {
  companyName: string;
  taxId: string;
  contactEmail: string;
  adminFullName: string;
  password: string;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export interface CreateOrderPayload {
  orderCode: string;
  customerName: string;
  customerPhone: string;
  deliveryAddress: string;
  latitude: number;
  longitude: number;
  weightKg: number;
  volumeM3: number;
  preferredDeliveryTimeStartUtc?: string | null;
  preferredDeliveryTimeEndUtc?: string | null;
}

export interface BulkCreateOrdersResponse {
  totalReceived: number;
  totalImported: number;
  totalFailed: number;
  errors: string[];
}

export interface UpsertVehiclePayload {
  plateNumber: string;
  model: string;
  maxWeightKg: number;
  maxVolumeM3: number;
}

export interface UpsertDriverPayload {
  firstName: string;
  lastName: string;
  phone: string;
  licenseNumber: string;
}

export interface DriverPerformanceMetric {
  driverId: string;
  driverName: string;
  status: Driver['status'];
  totalRoutes: number;
  completedRoutes: number;
  totalDeliveriesCompleted: number;
  totalDistanceKm: number;
  completionRatePercent: number;
}

export interface VehicleUtilizationMetric {
  vehicleId: string;
  plateNumber: string;
  model: string;
  status: Vehicle['status'];
  maxWeightKg: number;
  maxVolumeM3: number;
  assignedRoutesCount: number;
  totalDistanceKm: number;
  averageWeightUtilizationPercent: number;
}

export interface DashboardMetrics {
  totalOrders: number;
  pendingOrders: number;
  assignedOrders: number;
  deliveredOrders: number;
  failedOrders: number;
  deliveryCompletionRatePercent: number;
  totalRoutes: number;
  scheduledRoutes: number;
  inProgressRoutes: number;
  completedRoutes: number;
  cancelledRoutes: number;
  totalEstimatedDistanceKm: number;
  totalEstimatedDurationMinutes: number;
  totalWeightKg: number;
  totalVolumeM3: number;
  averageWeightUtilizationPercent: number;
  averageVolumeUtilizationPercent: number;
  driverPerformance: DriverPerformanceMetric[];
  vehicleUtilization: VehicleUtilizationMetric[];
}
