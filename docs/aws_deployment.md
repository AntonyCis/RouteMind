# Despliegue de RouteMind en AWS (Estrategia Free Tier / Costo $0)

Esta guía detalla los pasos exactos para desplegar **RouteMind** en AWS usando:
- **Backend (.NET 11):** AWS Lambda (`provided.al2023` self-contained) + HTTP API Gateway (**1M peticiones/mes gratis**).
- **Frontend (React + Vite):** Amazon S3 + CloudFront (**1 TB transferencia/mes gratis para siempre**).
- **Almacenamiento PoD:** Amazon S3 con Presigned URLs (**5 GB gratis por 12 meses**).
- **Base de Datos PostgreSQL + PostGIS:** Neon.tech Free Tier (costo $0 permanente) o AWS RDS `db.t4g.micro` (750 hrs/mes gratis por 12 meses).

---

## Paso 1: Lo que debes configurar en tu cuenta de AWS (1 sola vez)

1. **Crear una Alarma de Presupuesto ($1 USD):**
   - Entra a la consola de AWS $\to$ **Billing and Cost Management** $\to$ **Budgets** $\to$ **Create budget**.
   - Elige **Zero spend budget** (o un presupuesto mensual de `$1.00 USD`). Así recibirás un correo de inmediato si algún recurso sale del Free Tier.
2. **Crear un Usuario IAM para despliegues (no usar la cuenta Root):**
   - Ve a **IAM** $\to$ **Users** $\to$ **Create user** (ej. `routemind-deployer`).
   - Asígnale permisos de despliegue (`AdministratorAccess` para pruebas iniciales o permisos acotados a CloudFormation, Lambda, API Gateway, S3, CloudFront e IAM).
   - En **Security credentials** $\to$ **Create access key** (tipo *Command Line Interface (CLI)*) y guarda el `Access Key ID` y `Secret Access Key`.
3. **Instalar herramientas locales en Windows:**
   - [AWS CLI v2](https://aws.amazon.com/cli/)
   - [AWS SAM CLI](https://docs.aws.amazon.com/serverless-application-model/latest/developerguide/install-sam-cli.html)
   - Verifica en PowerShell:
     ```powershell
     aws --version
     sam --version
     aws configure
     ```
     *(Ingresa tu Access Key, Secret Key, región recomendada `us-east-1` y formato `json`)*.

---

## Paso 2: Base de Datos PostgreSQL + PostGIS ($0)

Puedes usar cualquiera de estas dos opciones:

- **Opción A (Recomendada, $0 para siempre, sin riesgo de cobro por horas):**
  1. Crea un proyecto gratuito en **[Neon.tech](https://neon.tech)** o **[Supabase](https://supabase.com)**.
  2. Ejecuta el script [init_database.sql](file:///c:/Users/Usuario/Documents/Antony%20Cisneros/Projects/Routemind/deploy/database/init_database.sql) en su editor SQL para habilitar `postgis` y crear todas las tablas.
  3. Copia tu cadena de conexión en formato Npgsql:
     `Host=ep-xxxx.us-east-1.aws.neon.tech;Database=neondb;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true`

- **Opción B (100% dentro de AWS Free Tier - 12 meses):**
  1. En AWS Console $\to$ **RDS** $\to$ **Create database** $\to$ **PostgreSQL** $\to$ plantilla **Free tier** (`db.t4g.micro`, acceso público habilitado temporalmente o dentro de la misma VPC).
  2. Ejecuta [init_database.sql](file:///c:/Users/Usuario/Documents/Antony%20Cisneros/Projects/Routemind/deploy/database/init_database.sql) contra el endpoint de RDS.

---

## Paso 3: Compilar y Desplegar Backend + Infraestructura con AWS SAM

Desde la raíz del proyecto (usando Docker para compilar el binario Linux de .NET 11 de forma limpia en Windows):

```powershell
sam build --use-container -t deploy/sam/template.yaml
sam deploy --guided -t deploy/sam/template.yaml
```

Durante `sam deploy --guided`, ingresa:
- **Stack Name:** `routemind-prod`
- **AWS Region:** `us-east-1`
- **Parameter DatabaseConnectionString:** *(tu cadena de conexión de Neon/RDS)*
- **Parameter JwtSecret:** *(una clave secreta aleatoria de al menos 32 caracteres)*
- Acepta crear roles IAM (`y`) y guardar `samconfig.toml`.

Al terminar, SAM imprimirá en pantalla los **Outputs**:
- `ApiEndpoint`: ej. `https://abc123xyz.execute-api.us-east-1.amazonaws.com`
- `FrontendUrl`: ej. `https://d123456abcdef.cloudfront.net`
- `FrontendBucketName`: ej. `routemind-web-123456789012-us-east-1`

---

## Paso 4: Compilar y Subir el Frontend React a S3 + CloudFront

1. Compila el frontend apuntando a tu nueva `ApiEndpoint`:
   ```powershell
   cd src/RouteMind.Web
   $env:VITE_API_URL="https://TU_API_ID.execute-api.us-east-1.amazonaws.com"
   npm run build
   ```
2. Sube la carpeta `dist/` al bucket S3 del frontend:
   ```powershell
   aws s3 sync dist/ s3://TU_FRONTEND_BUCKET_NAME --delete
   ```
3. ¡Listo! Abre la `FrontendUrl` (`https://....cloudfront.net`) en tu navegador y tendrás **RouteMind** funcionando en la nube con HTTPS y costo $0 en reposo.
