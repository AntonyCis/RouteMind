import * as XLSX from 'xlsx';
import type { CreateOrderPayload } from '../types';

export interface ParsedOrderRow {
  rowNumber: number;
  payload: CreateOrderPayload;
  isValid: boolean;
  errors: string[];
}

const COLUMN_ALIASES: Record<keyof CreateOrderPayload, string[]> = {
  orderCode: ['ordercode', 'codigo', 'code', 'codigopedido', 'pedido', 'nropedido', 'idpedido'],
  customerName: ['customername', 'cliente', 'nombrecliente', 'nombre', 'customer', 'destinatario'],
  customerPhone: ['customerphone', 'telefono', 'celular', 'phone', 'contacto'],
  deliveryAddress: ['deliveryaddress', 'direccion', 'address', 'direccionentrega', 'destino'],
  latitude: ['latitude', 'latitud', 'lat'],
  longitude: ['longitude', 'longitud', 'lon', 'lng'],
  weightKg: ['weightkg', 'peso', 'pesokg', 'weight', 'kg'],
  volumeM3: ['volumem3', 'volumen', 'volumenm3', 'volume', 'm3'],
  preferredDeliveryTimeStartUtc: ['preferreddeliverytimestartutc', 'horainicio', 'ventanainicio', 'timestart', 'desde'],
  preferredDeliveryTimeEndUtc: ['preferreddeliverytimeendutc', 'horafin', 'ventanafin', 'timeend', 'hasta']
};

function normalizeHeader(header: string): string {
  return header
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-z0-9]/g, '');
}

function getFieldValue(normalizedRow: Record<string, unknown>, field: keyof CreateOrderPayload): unknown {
  const aliases = COLUMN_ALIASES[field];
  for (const alias of aliases) {
    if (alias in normalizedRow && normalizedRow[alias] !== undefined && normalizedRow[alias] !== '') {
      return normalizedRow[alias];
    }
  }
  return undefined;
}

function parseNumber(value: unknown): number {
  if (typeof value === 'number') return value;
  if (typeof value === 'string') {
    const cleaned = value.trim().replace(',', '.');
    return Number(cleaned);
  }
  return NaN;
}

function parseOptionalUtcDate(value: unknown): string | null {
  if (value === undefined || value === null || value === '') return null;
  if (typeof value === 'number') {
    // Fecha serial de Excel
    const parsed = XLSX.SSF.parse_date_code(value);
    if (!parsed) return null;
    const date = new Date(Date.UTC(parsed.y, parsed.m - 1, parsed.d, parsed.H, parsed.M, parsed.S));
    return Number.isNaN(date.getTime()) ? null : date.toISOString();
  }
  const date = new Date(String(value).trim());
  return Number.isNaN(date.getTime()) ? null : date.toISOString();
}

export async function parseOrdersFile(file: File): Promise<ParsedOrderRow[]> {
  const buffer = await file.arrayBuffer();
  const workbook = XLSX.read(buffer, { type: 'array' });
  const firstSheetName = workbook.SheetNames[0];

  if (!firstSheetName) {
    return [];
  }

  const worksheet = workbook.Sheets[firstSheetName];
  const rawRows = XLSX.utils.sheet_to_json<Record<string, unknown>>(worksheet, { defval: '' });

  return rawRows
    .filter((row) => Object.values(row).some((val) => String(val).trim() !== ''))
    .map((rawRow, index) => {
      const normalizedRow: Record<string, unknown> = {};
      for (const [key, val] of Object.entries(rawRow)) {
        normalizedRow[normalizeHeader(key)] = val;
      }

      const orderCode = String(getFieldValue(normalizedRow, 'orderCode') ?? '').trim().toUpperCase();
      const customerName = String(getFieldValue(normalizedRow, 'customerName') ?? '').trim();
      const customerPhone = String(getFieldValue(normalizedRow, 'customerPhone') ?? '').trim();
      const deliveryAddress = String(getFieldValue(normalizedRow, 'deliveryAddress') ?? '').trim();
      const latitude = parseNumber(getFieldValue(normalizedRow, 'latitude'));
      const longitude = parseNumber(getFieldValue(normalizedRow, 'longitude'));
      const weightKg = parseNumber(getFieldValue(normalizedRow, 'weightKg'));
      const volumeM3 = parseNumber(getFieldValue(normalizedRow, 'volumeM3'));
      const startUtc = parseOptionalUtcDate(getFieldValue(normalizedRow, 'preferredDeliveryTimeStartUtc'));
      const endUtc = parseOptionalUtcDate(getFieldValue(normalizedRow, 'preferredDeliveryTimeEndUtc'));

      const errors: string[] = [];
      if (!orderCode) errors.push('Falta código');
      else if (orderCode.length > 50) errors.push('Código > 50 caracteres');

      if (!customerName) errors.push('Falta cliente');
      if (!deliveryAddress) errors.push('Falta dirección');

      if (Number.isNaN(latitude) || latitude < -90 || latitude > 90) {
        errors.push('Latitud inválida (-90 a 90)');
      }
      if (Number.isNaN(longitude) || longitude < -180 || longitude > 180) {
        errors.push('Longitud inválida (-180 a 180)');
      }
      if (Number.isNaN(weightKg) || weightKg < 0) {
        errors.push('Peso inválido');
      }
      if (Number.isNaN(volumeM3) || volumeM3 < 0) {
        errors.push('Volumen inválido');
      }
      if (startUtc && endUtc && new Date(endUtc) < new Date(startUtc)) {
        errors.push('Ventana horaria inválida');
      }

      const payload: CreateOrderPayload = {
        orderCode,
        customerName,
        customerPhone,
        deliveryAddress,
        latitude: Number.isNaN(latitude) ? 0 : latitude,
        longitude: Number.isNaN(longitude) ? 0 : longitude,
        weightKg: Number.isNaN(weightKg) ? 0 : weightKg,
        volumeM3: Number.isNaN(volumeM3) ? 0 : volumeM3,
        preferredDeliveryTimeStartUtc: startUtc,
        preferredDeliveryTimeEndUtc: endUtc
      };

      return {
        rowNumber: index + 1,
        payload,
        isValid: errors.length === 0,
        errors
      };
    });
}

export function downloadOrdersTemplate(format: 'xlsx' | 'csv'): void {
  const sampleData = [
    {
      Codigo: 'ORD-201',
      Cliente: 'Bodega San Martín',
      Telefono: '+51 991 222 333',
      Direccion: 'Av. Brasil 1450, Jesús María',
      Latitud: -12.0755,
      Longitud: -77.0522,
      PesoKg: 42.5,
      VolumenM3: 0.35
    },
    {
      Codigo: 'ORD-202',
      Cliente: 'Clínica Delgado',
      Telefono: '+51 982 333 444',
      Direccion: 'Av. Angamos Oeste 450, Miraflores',
      Latitud: -12.1132,
      Longitud: -77.0338,
      PesoKg: 18.0,
      VolumenM3: 0.15
    },
    {
      Codigo: 'ORD-203',
      Cliente: 'Distribuidora Sur',
      Telefono: '+51 973 444 555',
      Direccion: 'Av. Caminos del Inca 1820, Surco',
      Latitud: -12.1318,
      Longitud: -76.9895,
      PesoKg: 95.0,
      VolumenM3: 0.75
    }
  ];

  const worksheet = XLSX.utils.json_to_sheet(sampleData);
  const workbook = XLSX.utils.book_new();
  XLSX.utils.book_append_sheet(workbook, worksheet, 'Pedidos');

  if (format === 'csv') {
    XLSX.writeFile(workbook, 'plantilla_pedidos_routemind.csv', { bookType: 'csv' });
  } else {
    XLSX.writeFile(workbook, 'plantilla_pedidos_routemind.xlsx', { bookType: 'xlsx' });
  }
}
