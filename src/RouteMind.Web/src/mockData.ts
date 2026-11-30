import type { Vehicle, Driver, DeliveryOrder } from './types';

export const DEPOT_COORDINATES = {
  latitude: -12.0464, // Lima Centro / Almacén Central
  longitude: -77.0428,
  name: 'Almacén Central RouteMind'
};

export const INITIAL_VEHICLES: Vehicle[] = [
  { id: 'v1', plateNumber: 'ABC-123', model: 'Mercedes-Benz Sprinter', maxWeightKg: 2500, maxVolumeM3: 14.0, status: 'Available' },
  { id: 'v2', plateNumber: 'XYZ-789', model: 'Hyundai H100', maxWeightKg: 1500, maxVolumeM3: 8.5, status: 'Available' },
  { id: 'v3', plateNumber: 'FOR-456', model: 'Ford Transit', maxWeightKg: 2000, maxVolumeM3: 11.0, status: 'InRoute' }
];

export const INITIAL_DRIVERS: Driver[] = [
  { id: 'd1', firstName: 'Carlos', lastName: 'Gómez', phone: '+51 987 654 321', licenseNumber: 'Q-981241', status: 'Available' },
  { id: 'd2', firstName: 'Mateo', lastName: 'Vargas', phone: '+51 912 345 678', licenseNumber: 'Q-451239', status: 'Available' },
  { id: 'd3', firstName: 'Alejandro', lastName: 'Ríos', phone: '+51 976 543 210', licenseNumber: 'Q-783210', status: 'OnDuty' }
];

export const INITIAL_ORDERS: DeliveryOrder[] = [
  {
    id: 'ord-1',
    orderCode: 'ORD-101',
    customerName: 'Supermercados Metro Miraflores',
    customerPhone: '+51 999 111 222',
    deliveryAddress: 'Av. Alfredo Benavides 415, Miraflores',
    latitude: -12.1265,
    longitude: -77.0278,
    weightKg: 180,
    volumeM3: 1.2,
    status: 'Pending'
  },
  {
    id: 'ord-2',
    orderCode: 'ORD-102',
    customerName: 'Farmacia Universal San Isidro',
    customerPhone: '+51 988 222 333',
    deliveryAddress: 'Av. Las Begonias 320, San Isidro',
    latitude: -12.0950,
    longitude: -77.0320,
    weightKg: 45,
    volumeM3: 0.3,
    status: 'Pending'
  },
  {
    id: 'ord-3',
    orderCode: 'ORD-103',
    customerName: 'Restaurante El Rincón Surquillo',
    customerPhone: '+51 977 333 444',
    deliveryAddress: 'Calle Lizardo Montero 240, Surquillo',
    latitude: -12.1150,
    longitude: -77.0180,
    weightKg: 120,
    volumeM3: 0.8,
    status: 'Pending'
  },
  {
    id: 'ord-4',
    orderCode: 'ORD-104',
    customerName: 'Librería Crisol San Borja',
    customerPhone: '+51 966 444 555',
    deliveryAddress: 'Av. Aviación 2500, San Borja',
    latitude: -12.0880,
    longitude: -77.0010,
    weightKg: 65,
    volumeM3: 0.4,
    status: 'Pending'
  },
  {
    id: 'ord-5',
    orderCode: 'ORD-105',
    customerName: 'Café Cultural Barranco',
    customerPhone: '+51 955 555 666',
    deliveryAddress: 'Av. Pedro de Osma 135, Barranco',
    latitude: -12.1510,
    longitude: -77.0210,
    weightKg: 85,
    volumeM3: 0.6,
    status: 'Pending'
  }
];
