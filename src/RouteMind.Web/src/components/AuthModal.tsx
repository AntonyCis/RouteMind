import React, { useState } from 'react';
import { Building2, Mail, Lock, User, FileText, X, AlertCircle, CheckCircle2, ArrowRight } from 'lucide-react';
import { api } from '../services/api';
import type { RegisterTenantPayload, LoginPayload } from '../types';

interface AuthModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

export const AuthModal: React.FC<AuthModalProps> = ({ isOpen, onClose, onSuccess }) => {
  const [activeTab, setActiveTab] = useState<'register' | 'login'>('register');
  const [isLoading, setIsLoading] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Form State - Registro
  const [registerData, setRegisterData] = useState<RegisterTenantPayload>({
    companyName: '',
    taxId: '',
    contactEmail: '',
    adminFullName: '',
    password: ''
  });

  // Form State - Login
  const [loginData, setLoginData] = useState<LoginPayload>({
    email: '',
    password: ''
  });

  if (!isOpen) return null;

  const handleRegister = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    const result = await api.registerTenant(registerData);

    if (result.success) {
      setSuccessMessage(`¡Empresa "${result.data?.tenantName}" registrada exitosamente!`);
      setTimeout(() => {
        onSuccess();
        onClose();
      }, 1200);
    } else {
      setErrorMessage(result.error || 'Error al registrar la empresa');
    }

    setIsLoading(false);
  };

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    const result = await api.login(loginData);

    if (result.success) {
      setSuccessMessage(`Bienvenido(a), ${result.data?.fullName} (${result.data?.tenantName})`);
      setTimeout(() => {
        onSuccess();
        onClose();
      }, 1000);
    } else {
      setErrorMessage(result.error || 'Error al iniciar sesión');
    }

    setIsLoading(false);
  };

  return (
    <div className="auth-modal-backdrop">
      <div className="auth-modal-card">
        <div className="auth-modal-header">
          <div>
            <h3 className="auth-title">
              {activeTab === 'register' ? 'Registrar Empresa Logística' : 'Acceso a Organización'}
            </h3>
            <span className="auth-subtitle">
              {activeTab === 'register'
                ? 'Crea tu espacio de trabajo SaaS multi-empresa con aislamiento total'
                : 'Ingresa con las credenciales de tu cuenta corporativa'}
            </span>
          </div>
          <button type="button" onClick={onClose} className="btn-close-modal">
            <X size={20} />
          </button>
        </div>

        {/* Selector de Pestañas */}
        <div className="auth-tabs">
          <button
            type="button"
            className={`auth-tab-btn ${activeTab === 'register' ? 'active' : ''}`}
            onClick={() => {
              setActiveTab('register');
              setErrorMessage(null);
            }}
          >
            <Building2 size={15} /> Registrar Empresa (SaaS)
          </button>
          <button
            type="button"
            className={`auth-tab-btn ${activeTab === 'login' ? 'active' : ''}`}
            onClick={() => {
              setActiveTab('login');
              setErrorMessage(null);
            }}
          >
            <User size={15} /> Iniciar Sesión
          </button>
        </div>

        {/* Alertas de Éxito / Error */}
        {errorMessage && (
          <div className="auth-alert error">
            <AlertCircle size={16} />
            <span>{errorMessage}</span>
          </div>
        )}

        {successMessage && (
          <div className="auth-alert success">
            <CheckCircle2 size={16} />
            <span>{successMessage}</span>
          </div>
        )}

        {/* Formulario Registro */}
        {activeTab === 'register' ? (
          <form onSubmit={handleRegister} className="auth-form">
            <div className="form-group">
              <label className="label">
                <Building2 size={13} /> Nombre de la Empresa / Razón Social:
              </label>
              <input
                type="text"
                required
                placeholder="Ej: Distribuidora Los Andes SAC"
                value={registerData.companyName}
                onChange={(e) => setRegisterData({ ...registerData, companyName: e.target.value })}
                className="select-input"
              />
            </div>

            <div className="form-row-2">
              <div className="form-group">
                <label className="label">
                  <FileText size={13} /> RUC / Identificación Fiscal:
                </label>
                <input
                  type="text"
                  required
                  placeholder="Ej: 20609876543"
                  value={registerData.taxId}
                  onChange={(e) => setRegisterData({ ...registerData, taxId: e.target.value })}
                  className="select-input"
                />
              </div>

              <div className="form-group">
                <label className="label">
                  <Mail size={13} /> Correo Corporativo:
                </label>
                <input
                  type="email"
                  required
                  placeholder="contacto@empresa.com"
                  value={registerData.contactEmail}
                  onChange={(e) => setRegisterData({ ...registerData, contactEmail: e.target.value })}
                  className="select-input"
                />
              </div>
            </div>

            <div className="form-row-2">
              <div className="form-group">
                <label className="label">
                  <User size={13} /> Nombre del Administrador:
                </label>
                <input
                  type="text"
                  required
                  placeholder="Ej: Juan Pérez"
                  value={registerData.adminFullName}
                  onChange={(e) => setRegisterData({ ...registerData, adminFullName: e.target.value })}
                  className="select-input"
                />
              </div>

              <div className="form-group">
                <label className="label">
                  <Lock size={13} /> Contraseña (mín. 8 caracteres):
                </label>
                <input
                  type="password"
                  required
                  minLength={8}
                  placeholder="••••••••"
                  value={registerData.password}
                  onChange={(e) => setRegisterData({ ...registerData, password: e.target.value })}
                  className="select-input"
                />
              </div>
            </div>

            <button type="submit" disabled={isLoading} className="btn-primary auth-submit">
              {isLoading ? 'Registrando en PostgreSQL...' : (
                <>
                  Crear Espacio de Trabajo SaaS <ArrowRight size={16} />
                </>
              )}
            </button>
          </form>
        ) : (
          /* Formulario Login */
          <form onSubmit={handleLogin} className="auth-form">
            <div className="form-group">
              <label className="label">
                <Mail size={13} /> Correo Electrónico:
              </label>
              <input
                type="email"
                required
                placeholder="tu.correo@empresa.com"
                value={loginData.email}
                onChange={(e) => setLoginData({ ...loginData, email: e.target.value })}
                className="select-input"
              />
            </div>

            <div className="form-group">
              <label className="label">
                <Lock size={13} /> Contraseña:
              </label>
              <input
                type="password"
                required
                placeholder="••••••••"
                value={loginData.password}
                onChange={(e) => setLoginData({ ...loginData, password: e.target.value })}
                className="select-input"
              />
            </div>

            <button type="submit" disabled={isLoading} className="btn-primary auth-submit">
              {isLoading ? 'Autenticando...' : (
                <>
                  Ingresar a RouteMind <ArrowRight size={16} />
                </>
              )}
            </button>
          </form>
        )}
      </div>
    </div>
  );
};
