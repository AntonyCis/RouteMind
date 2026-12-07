import React, { useState, useMemo } from 'react';
import {
  Truck,
  User,
  Plus,
  Pencil,
  Trash2,
  Search,
  Phone,
  CreditCard,
  Weight,
  Box,
  X,
  AlertCircle,
  Check
} from 'lucide-react';
import type { Vehicle, Driver, UpsertVehiclePayload, UpsertDriverPayload } from '../types';

interface FleetManagementViewProps {
  vehicles: Vehicle[];
  drivers: Driver[];
  onCreateVehicle: (payload: UpsertVehiclePayload) => Promise<{ success: boolean; error?: string }>;
  onUpdateVehicle: (id: string, payload: UpsertVehiclePayload) => Promise<{ success: boolean; error?: string }>;
  onUpdateVehicleStatus: (id: string, status: Vehicle['status']) => Promise<{ success: boolean; error?: string }>;
  onDeleteVehicle: (id: string) => Promise<{ success: boolean; error?: string }>;
  onCreateDriver: (payload: UpsertDriverPayload) => Promise<{ success: boolean; error?: string }>;
  onUpdateDriver: (id: string, payload: UpsertDriverPayload) => Promise<{ success: boolean; error?: string }>;
  onUpdateDriverStatus: (id: string, status: Driver['status']) => Promise<{ success: boolean; error?: string }>;
  onDeleteDriver: (id: string) => Promise<{ success: boolean; error?: string }>;
}

const VEHICLE_STATUS_LABELS: Record<Vehicle['status'], string> = {
  Available: 'Disponible',
  InRoute: 'En Ruta',
  Maintenance: 'Mantenimiento',
  Inactive: 'Inactivo'
};

const DRIVER_STATUS_LABELS: Record<Driver['status'], string> = {
  Available: 'Disponible',
  OnDuty: 'En Turno',
  OnBreak: 'En Pausa',
  OffDuty: 'Fuera de Servicio'
};

export const FleetManagementView: React.FC<FleetManagementViewProps> = ({
  vehicles,
  drivers,
  onCreateVehicle,
  onUpdateVehicle,
  onUpdateVehicleStatus,
  onDeleteVehicle,
  onCreateDriver,
  onUpdateDriver,
  onUpdateDriverStatus,
  onDeleteDriver
}) => {
  // Filtros
  const [vehicleSearch, setVehicleSearch] = useState('');
  const [vehicleStatusFilter, setVehicleStatusFilter] = useState('');
  const [driverSearch, setDriverSearch] = useState('');
  const [driverStatusFilter, setDriverStatusFilter] = useState('');

  // Modal Vehículo
  const [isVehicleModalOpen, setIsVehicleModalOpen] = useState(false);
  const [editingVehicleId, setEditingVehicleId] = useState<string | null>(null);
  const [vehicleForm, setVehicleForm] = useState<UpsertVehiclePayload>({
    plateNumber: '',
    model: '',
    maxWeightKg: 1500,
    maxVolumeM3: 10
  });
  const [vehicleError, setVehicleError] = useState<string | null>(null);
  const [isSavingVehicle, setIsSavingVehicle] = useState(false);

  // Modal Conductor
  const [isDriverModalOpen, setIsDriverModalOpen] = useState(false);
  const [editingDriverId, setEditingDriverId] = useState<string | null>(null);
  const [driverForm, setDriverForm] = useState<UpsertDriverPayload>({
    firstName: '',
    lastName: '',
    phone: '',
    licenseNumber: ''
  });
  const [driverError, setDriverError] = useState<string | null>(null);
  const [isSavingDriver, setIsSavingDriver] = useState(false);

  // Confirmación de eliminación
  const [confirmDeleteVehicleId, setConfirmDeleteVehicleId] = useState<string | null>(null);
  const [confirmDeleteDriverId, setConfirmDeleteDriverId] = useState<string | null>(null);

  const filteredVehicles = useMemo(() => {
    return vehicles.filter((v) => {
      if (vehicleStatusFilter && v.status !== vehicleStatusFilter) return false;
      if (vehicleSearch.trim()) {
        const q = vehicleSearch.toLowerCase();
        return v.plateNumber.toLowerCase().includes(q) || v.model.toLowerCase().includes(q);
      }
      return true;
    });
  }, [vehicles, vehicleStatusFilter, vehicleSearch]);

  const filteredDrivers = useMemo(() => {
    return drivers.filter((d) => {
      if (driverStatusFilter && d.status !== driverStatusFilter) return false;
      if (driverSearch.trim()) {
        const q = driverSearch.toLowerCase();
        const fullName = `${d.firstName} ${d.lastName}`.toLowerCase();
        return (
          fullName.includes(q) ||
          d.licenseNumber.toLowerCase().includes(q) ||
          d.phone.toLowerCase().includes(q)
        );
      }
      return true;
    });
  }, [drivers, driverStatusFilter, driverSearch]);

  // Handlers Vehículos
  const openCreateVehicle = () => {
    setEditingVehicleId(null);
    setVehicleForm({ plateNumber: '', model: '', maxWeightKg: 1500, maxVolumeM3: 10 });
    setVehicleError(null);
    setIsVehicleModalOpen(true);
  };

  const openEditVehicle = (vehicle: Vehicle) => {
    setEditingVehicleId(vehicle.id);
    setVehicleForm({
      plateNumber: vehicle.plateNumber,
      model: vehicle.model,
      maxWeightKg: vehicle.maxWeightKg,
      maxVolumeM3: vehicle.maxVolumeM3
    });
    setVehicleError(null);
    setIsVehicleModalOpen(true);
  };

  const handleVehicleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSavingVehicle(true);
    setVehicleError(null);

    const res = editingVehicleId
      ? await onUpdateVehicle(editingVehicleId, vehicleForm)
      : await onCreateVehicle(vehicleForm);

    if (res.success) {
      setIsVehicleModalOpen(false);
    } else {
      setVehicleError(res.error || 'No se pudo guardar el vehículo.');
    }
    setIsSavingVehicle(false);
  };

  // Handlers Conductores
  const openCreateDriver = () => {
    setEditingDriverId(null);
    setDriverForm({ firstName: '', lastName: '', phone: '', licenseNumber: '' });
    setDriverError(null);
    setIsDriverModalOpen(true);
  };

  const openEditDriver = (driver: Driver) => {
    setEditingDriverId(driver.id);
    setDriverForm({
      firstName: driver.firstName,
      lastName: driver.lastName,
      phone: driver.phone,
      licenseNumber: driver.licenseNumber
    });
    setDriverError(null);
    setIsDriverModalOpen(true);
  };

  const handleDriverSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSavingDriver(true);
    setDriverError(null);

    const res = editingDriverId
      ? await onUpdateDriver(editingDriverId, driverForm)
      : await onCreateDriver(driverForm);

    if (res.success) {
      setIsDriverModalOpen(false);
    } else {
      setDriverError(res.error || 'No se pudo guardar el conductor.');
    }
    setIsSavingDriver(false);
  };

  return (
    <div className="fleet-view-container">
      {/* KPIs de Flota y Conductores */}
      <div className="fleet-kpi-strip">
        <div className="fleet-kpi-card">
          <span className="metric-label">Total Vehículos</span>
          <span className="metric-value">{vehicles.length}</span>
        </div>
        <div className="fleet-kpi-card">
          <span className="metric-label">Vehículos Disponibles</span>
          <span className="metric-value text-emerald">
            {vehicles.filter((v) => v.status === 'Available').length}
          </span>
        </div>
        <div className="fleet-kpi-card">
          <span className="metric-label">Vehículos En Ruta</span>
          <span className="metric-value" style={{ color: '#fbbf24' }}>
            {vehicles.filter((v) => v.status === 'InRoute').length}
          </span>
        </div>
        <div className="fleet-kpi-card">
          <span className="metric-label">Total Conductores</span>
          <span className="metric-value">{drivers.length}</span>
        </div>
        <div className="fleet-kpi-card">
          <span className="metric-label">Conductores Disponibles</span>
          <span className="metric-value text-emerald">
            {drivers.filter((d) => d.status === 'Available').length}
          </span>
        </div>
        <div className="fleet-kpi-card">
          <span className="metric-label">Conductores En Turno</span>
          <span className="metric-value" style={{ color: '#fbbf24' }}>
            {drivers.filter((d) => d.status === 'OnDuty').length}
          </span>
        </div>
      </div>

      {/* Dos columnas: Vehículos & Conductores */}
      <div className="fleet-columns">
        {/* Columna Izquierda: Vehículos */}
        <section className="fleet-panel">
          <div className="fleet-panel-header">
            <h3 className="card-title" style={{ marginBottom: 0 }}>
              <Truck size={18} className="text-primary" /> Flota de Vehículos ({filteredVehicles.length})
            </h3>
            <button type="button" onClick={openCreateVehicle} className="btn-action-primary">
              <Plus size={14} /> Nuevo Vehículo
            </button>
          </div>

          <div className="fleet-filters-row">
            <div className="search-box" style={{ flex: 1, marginBottom: 0 }}>
              <Search size={14} className="icon-subtle" />
              <input
                type="text"
                placeholder="Buscar placa o modelo..."
                value={vehicleSearch}
                onChange={(e) => setVehicleSearch(e.target.value)}
                className="search-input"
              />
            </div>
            <select
              value={vehicleStatusFilter}
              onChange={(e) => setVehicleStatusFilter(e.target.value)}
              className="select-input"
              style={{ width: 170 }}
            >
              <option value="">Todos los estados</option>
              <option value="Available">Disponible</option>
              <option value="InRoute">En Ruta</option>
              <option value="Maintenance">Mantenimiento</option>
              <option value="Inactive">Inactivo</option>
            </select>
          </div>

          <div className="fleet-cards-list">
            {filteredVehicles.length === 0 ? (
              <div className="empty-history-card">
                <Truck size={30} className="icon-empty" />
                <p>No hay vehículos que coincidan con el filtro.</p>
              </div>
            ) : (
              filteredVehicles.map((vehicle) => (
                <div key={vehicle.id} className="fleet-card">
                  <div className="fleet-card-main">
                    <div className="fleet-card-title-row">
                      <span className="fleet-plate">{vehicle.plateNumber}</span>
                      <span className="fleet-model">{vehicle.model || 'Sin modelo'}</span>
                    </div>
                    <div className="fleet-specs">
                      <span><Weight size={12} /> Máx. {vehicle.maxWeightKg} kg</span>
                      <span><Box size={12} /> Máx. {vehicle.maxVolumeM3} m³</span>
                    </div>
                  </div>

                  <div className="fleet-card-actions">
                    <select
                      value={vehicle.status}
                      onChange={(e) => onUpdateVehicleStatus(vehicle.id, e.target.value as Vehicle['status'])}
                      className={`status-select status-pill-${vehicle.status.toLowerCase()}`}
                      title="Cambiar disponibilidad"
                    >
                      {Object.entries(VEHICLE_STATUS_LABELS).map(([val, label]) => (
                        <option key={val} value={val}>{label}</option>
                      ))}
                    </select>

                    <button
                      type="button"
                      onClick={() => openEditVehicle(vehicle)}
                      className="btn-icon-square"
                      title="Editar vehículo"
                    >
                      <Pencil size={13} />
                    </button>

                    {confirmDeleteVehicleId === vehicle.id ? (
                      <button
                        type="button"
                        onClick={() => {
                          onDeleteVehicle(vehicle.id);
                          setConfirmDeleteVehicleId(null);
                        }}
                        className="btn-icon-square danger-confirm"
                        title="Confirmar eliminación"
                      >
                        <Check size={13} />
                      </button>
                    ) : (
                      <button
                        type="button"
                        onClick={() => setConfirmDeleteVehicleId(vehicle.id)}
                        className="btn-icon-square danger"
                        title="Eliminar vehículo"
                      >
                        <Trash2 size={13} />
                      </button>
                    )}
                  </div>
                </div>
              ))
            )}
          </div>
        </section>

        {/* Columna Derecha: Conductores */}
        <section className="fleet-panel">
          <div className="fleet-panel-header">
            <h3 className="card-title" style={{ marginBottom: 0 }}>
              <User size={18} className="text-primary" /> Equipo de Conductores ({filteredDrivers.length})
            </h3>
            <button type="button" onClick={openCreateDriver} className="btn-action-primary">
              <Plus size={14} /> Nuevo Conductor
            </button>
          </div>

          <div className="fleet-filters-row">
            <div className="search-box" style={{ flex: 1, marginBottom: 0 }}>
              <Search size={14} className="icon-subtle" />
              <input
                type="text"
                placeholder="Buscar nombre, licencia o teléfono..."
                value={driverSearch}
                onChange={(e) => setDriverSearch(e.target.value)}
                className="search-input"
              />
            </div>
            <select
              value={driverStatusFilter}
              onChange={(e) => setDriverStatusFilter(e.target.value)}
              className="select-input"
              style={{ width: 170 }}
            >
              <option value="">Todos los estados</option>
              <option value="Available">Disponible</option>
              <option value="OnDuty">En Turno</option>
              <option value="OnBreak">En Pausa</option>
              <option value="OffDuty">Fuera de Servicio</option>
            </select>
          </div>

          <div className="fleet-cards-list">
            {filteredDrivers.length === 0 ? (
              <div className="empty-history-card">
                <User size={30} className="icon-empty" />
                <p>No hay conductores que coincidan con el filtro.</p>
              </div>
            ) : (
              filteredDrivers.map((driver) => (
                <div key={driver.id} className="fleet-card">
                  <div className="fleet-card-main">
                    <div className="fleet-card-title-row">
                      <span className="fleet-driver-name">{driver.firstName} {driver.lastName}</span>
                    </div>
                    <div className="fleet-specs">
                      <span><CreditCard size={12} /> Lic: {driver.licenseNumber}</span>
                      <span><Phone size={12} /> {driver.phone}</span>
                    </div>
                  </div>

                  <div className="fleet-card-actions">
                    <select
                      value={driver.status}
                      onChange={(e) => onUpdateDriverStatus(driver.id, e.target.value as Driver['status'])}
                      className={`status-select status-pill-${driver.status.toLowerCase()}`}
                      title="Cambiar disponibilidad"
                    >
                      {Object.entries(DRIVER_STATUS_LABELS).map(([val, label]) => (
                        <option key={val} value={val}>{label}</option>
                      ))}
                    </select>

                    <button
                      type="button"
                      onClick={() => openEditDriver(driver)}
                      className="btn-icon-square"
                      title="Editar conductor"
                    >
                      <Pencil size={13} />
                    </button>

                    {confirmDeleteDriverId === driver.id ? (
                      <button
                        type="button"
                        onClick={() => {
                          onDeleteDriver(driver.id);
                          setConfirmDeleteDriverId(null);
                        }}
                        className="btn-icon-square danger-confirm"
                        title="Confirmar eliminación"
                      >
                        <Check size={13} />
                      </button>
                    ) : (
                      <button
                        type="button"
                        onClick={() => setConfirmDeleteDriverId(driver.id)}
                        className="btn-icon-square danger"
                        title="Eliminar conductor"
                      >
                        <Trash2 size={13} />
                      </button>
                    )}
                  </div>
                </div>
              ))
            )}
          </div>
        </section>
      </div>

      {/* Modal Crear / Editar Vehículo */}
      {isVehicleModalOpen && (
        <div className="auth-modal-backdrop">
          <div className="auth-modal-card">
            <div className="auth-modal-header">
              <div>
                <h3 className="auth-title">
                  {editingVehicleId ? 'Editar Vehículo' : 'Registrar Nuevo Vehículo'}
                </h3>
                <span className="auth-subtitle">
                  Define la placa, modelo y capacidades máximas de carga
                </span>
              </div>
              <button type="button" onClick={() => setIsVehicleModalOpen(false)} className="btn-close-modal">
                <X size={20} />
              </button>
            </div>

            {vehicleError && (
              <div className="auth-alert error">
                <AlertCircle size={16} />
                <span>{vehicleError}</span>
              </div>
            )}

            <form onSubmit={handleVehicleSubmit} className="auth-form">
              <div className="form-row-2">
                <div className="form-group">
                  <label className="label">Placa del Vehículo *</label>
                  <input
                    type="text"
                    required
                    maxLength={20}
                    placeholder="Ej: ABC-123"
                    value={vehicleForm.plateNumber}
                    onChange={(e) => setVehicleForm({ ...vehicleForm, plateNumber: e.target.value.toUpperCase() })}
                    className="select-input"
                  />
                </div>
                <div className="form-group">
                  <label className="label">Marca / Modelo</label>
                  <input
                    type="text"
                    maxLength={100}
                    placeholder="Ej: Mercedes Sprinter"
                    value={vehicleForm.model}
                    onChange={(e) => setVehicleForm({ ...vehicleForm, model: e.target.value })}
                    className="select-input"
                  />
                </div>
              </div>

              <div className="form-row-2">
                <div className="form-group">
                  <label className="label">Capacidad Máxima (kg) *</label>
                  <input
                    type="number"
                    required
                    min={1}
                    step="0.1"
                    value={vehicleForm.maxWeightKg}
                    onChange={(e) => setVehicleForm({ ...vehicleForm, maxWeightKg: Number(e.target.value) })}
                    className="select-input"
                  />
                </div>
                <div className="form-group">
                  <label className="label">Volumen Máximo (m³) *</label>
                  <input
                    type="number"
                    required
                    min={0.1}
                    step="0.1"
                    value={vehicleForm.maxVolumeM3}
                    onChange={(e) => setVehicleForm({ ...vehicleForm, maxVolumeM3: Number(e.target.value) })}
                    className="select-input"
                  />
                </div>
              </div>

              <div className="bulk-footer">
                <button type="button" onClick={() => setIsVehicleModalOpen(false)} className="btn-secondary">
                  Cancelar
                </button>
                <button type="submit" disabled={isSavingVehicle} className="btn-primary" style={{ width: 'auto', padding: '10px 20px' }}>
                  {isSavingVehicle ? 'Guardando...' : editingVehicleId ? 'Guardar Cambios' : 'Registrar Vehículo'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal Crear / Editar Conductor */}
      {isDriverModalOpen && (
        <div className="auth-modal-backdrop">
          <div className="auth-modal-card">
            <div className="auth-modal-header">
              <div>
                <h3 className="auth-title">
                  {editingDriverId ? 'Editar Conductor' : 'Registrar Nuevo Conductor'}
                </h3>
                <span className="auth-subtitle">
                  Ingresa los datos de contacto y licencia de conducir
                </span>
              </div>
              <button type="button" onClick={() => setIsDriverModalOpen(false)} className="btn-close-modal">
                <X size={20} />
              </button>
            </div>

            {driverError && (
              <div className="auth-alert error">
                <AlertCircle size={16} />
                <span>{driverError}</span>
              </div>
            )}

            <form onSubmit={handleDriverSubmit} className="auth-form">
              <div className="form-row-2">
                <div className="form-group">
                  <label className="label">Nombre *</label>
                  <input
                    type="text"
                    required
                    maxLength={100}
                    placeholder="Ej: Carlos"
                    value={driverForm.firstName}
                    onChange={(e) => setDriverForm({ ...driverForm, firstName: e.target.value })}
                    className="select-input"
                  />
                </div>
                <div className="form-group">
                  <label className="label">Apellido *</label>
                  <input
                    type="text"
                    required
                    maxLength={100}
                    placeholder="Ej: Gómez"
                    value={driverForm.lastName}
                    onChange={(e) => setDriverForm({ ...driverForm, lastName: e.target.value })}
                    className="select-input"
                  />
                </div>
              </div>

              <div className="form-row-2">
                <div className="form-group">
                  <label className="label">Teléfono / Celular *</label>
                  <input
                    type="text"
                    required
                    maxLength={30}
                    placeholder="Ej: +51 987 654 321"
                    value={driverForm.phone}
                    onChange={(e) => setDriverForm({ ...driverForm, phone: e.target.value })}
                    className="select-input"
                  />
                </div>
                <div className="form-group">
                  <label className="label">Nro. Licencia *</label>
                  <input
                    type="text"
                    required
                    maxLength={50}
                    placeholder="Ej: Q-981241"
                    value={driverForm.licenseNumber}
                    onChange={(e) => setDriverForm({ ...driverForm, licenseNumber: e.target.value })}
                    className="select-input"
                  />
                </div>
              </div>

              <div className="bulk-footer">
                <button type="button" onClick={() => setIsDriverModalOpen(false)} className="btn-secondary">
                  Cancelar
                </button>
                <button type="submit" disabled={isSavingDriver} className="btn-primary" style={{ width: 'auto', padding: '10px 20px' }}>
                  {isSavingDriver ? 'Guardando...' : editingDriverId ? 'Guardar Cambios' : 'Registrar Conductor'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
