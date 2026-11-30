# Configuración de Base de Datos Local (PostgreSQL + PostGIS)

## 1. Iniciar los Servicios con Docker Compose
Desde la raíz del repositorio, ejecuta:

```bash
docker compose up -d
```

Esto levantará automáticamente:
1. **PostgreSQL 16 + PostGIS 3.4** en el puerto `5432`.
   - Base de datos: `routemind_db`
   - Usuario: `postgres`
   - Contraseña: `postgres`
   - **Auto-Inicialización:** Al iniciar por primera vez, Docker monta y ejecuta automáticamente [init_database.sql](file:///c:/Users/Usuario/Documents/Antony%20Cisneros/Projects/Routemind/deploy/database/init_database.sql), creando la extensión PostGIS y todas las tablas e índices.
2. **Adminer (Gestor Web de Base de Datos)** en `http://localhost:8080`.
   - Sistema: PostgreSQL
   - Servidor: `postgres`
   - Usuario: `postgres`
   - Contraseña: `postgres`
   - Base de datos: `routemind_db`

---

## 2. Cadena de Conexión en la API (.NET 11)
El archivo [appsettings.json](file:///c:/Users/Usuario/Documents/Antony%20Cisneros/Projects/Routemind/src/RouteMind.Api/appsettings.json) ya viene preconfigurado con:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=routemind_db;Username=postgres;Password=postgres"
}
```

---

## 3. Comandos Útiles

* **Ver estado de los contenedores:**
  ```bash
  docker compose ps
  ```

* **Ver logs de PostgreSQL:**
  ```bash
  docker compose logs -f postgres
  ```

* **Detener los contenedores:**
  ```bash
  docker compose down
  ```

* **Reiniciar desde cero (borrar datos y recrear tablas limpias):**
  ```bash
  docker compose down -v
  docker compose up -d
  ```
