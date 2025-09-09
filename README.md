# 🚀 Mini Processor - Sistema de Procesamiento de Mensajes

Un sistema completo que simula un patrón arquitectónico **Receiver/Processor** usando **Azure Storage Queues** localmente con **Azurite** y **.NET 8**.

## 📋 Tabla de Contenidos

- [🎯 Descripción del Proyecto](#-descripción-del-proyecto)
- [🏗️ Arquitectura](#️-arquitectura)
- [📦 Componentes](#-componentes)
- [⚙️ Requisitos Previos](#️-requisitos-previos)
- [🚀 Instalación y Configuración](#-instalación-y-configuración)
- [▶️ Cómo Ejecutar](#️-cómo-ejecutar)
- [🧪 Pruebas del Sistema](#-pruebas-del-sistema)
- [📁 Estructura del Proyecto](#-estructura-del-proyecto)
- [🔧 Configuración Avanzada](#-configuración-avanzada)
- [🐛 Solución de Problemas](#-solución-de-problemas)
- [📚 Documentación Técnica](#-documentación-técnica)

## 🎯 Descripción del Proyecto

Este proyecto implementa un **sistema de procesamiento de mensajes** que simula un flujo común en aplicaciones modernas:

1. **ReceiverApp** - Recibe mensajes y los envía a una cola
2. **ProcessorApp** - Lee mensajes de la cola y los procesa consultando una API
3. **EchoApi** - API de prueba que responde a las consultas
4. **Azurite** - Simulador local de Azure Storage

### 🎁 Características Implementadas

- ✅ **Manejo robusto de errores** con reintentos exponenciales
- ✅ **Dead Letter Queue (DLQ)** para mensajes problemáticos
- ✅ **Soporte para archivos .env** con DotNetEnv
- ✅ **Variables de entorno configurables**
- ✅ **Timeout y resilencia** en conexiones HTTP
- ✅ **Jitter en reintentos** para evitar thundering herd
- ✅ **Poison message handling** con umbral configurable

## 🏗️ Arquitectura

```mermaid
graph TD
    A[Usuario] -->|Envía mensaje| B[ReceiverApp]
    B -->|Publica en cola| C[Azurite Queue]
    C -->|Lee mensaje| D[ProcessorApp]
    D -->|Consulta API| E[EchoApi]
    E -->|Respuesta| D
    D -->|Procesa y elimina| C
    D -->|Logs| F[Consola]
```

## 📦 Componentes

### 🔵 **ReceiverApp**
- **Función:** Recibe mensajes por consola y los publica en la cola
- **Tecnología:** .NET 8 Console Application
- **Dependencias:** Azure.Storage.Queues, DotNetEnv

### 🟢 **ProcessorApp**
- **Función:** Lee mensajes de la cola y los procesa consultando la API
- **Tecnología:** .NET 8 Console Application
- **Dependencias:** Azure.Storage.Queues, DotNetEnv, System.Net.Http

### 🟡 **EchoApi**
- **Función:** API de prueba que responde a las consultas
- **Tecnología:** .NET 8 Web API
- **Endpoint:** `GET /say?text={mensaje}`

### 🔴 **Azurite**
- **Función:** Simulador local de Azure Storage
- **Tecnología:** Node.js
- **Puertos:** 10000 (Blob), 10001 (Queue), 10002 (Table)

## ⚙️ Requisitos Previos

### 📋 Software Requerido

- **.NET 8 SDK** - [Descargar aquí](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Node.js** (v18 o superior) - [Descargar aquí](https://nodejs.org/)
- **Azurite** - Se instala con npm
- **Git** (opcional) - Para clonar el repositorio

### 🔍 Verificar Instalación

```bash
# Verificar .NET
dotnet --version
# Debe mostrar: 8.x.x

# Verificar Node.js
node --version
# Debe mostrar: v18.x.x o superior

# Verificar npm
npm --version
# Debe mostrar: 9.x.x o superior
```

## 🚀 Instalación y Configuración

### 1️⃣ **Clonar el Repositorio**

```bash
git clone <https://github.com/mkserna/mini-procesador-mensajes.git>
cd mini-processor
```

### 2️⃣ **Instalar Azurite**

```bash
# Instalar Azurite globalmente
npm install -g azurite

# Verificar instalación
azurite --version
```

### 3️⃣ **Restaurar Dependencias .NET**

```bash
# Restaurar dependencias de EchoApi
cd EchoApi
dotnet restore

# Restaurar dependencias de ProcessorApp
cd ../ProcessorApp
dotnet restore

# Restaurar dependencias de ReceiverApp
cd ../ReceiverApp
dotnet restore

# Volver al directorio raíz
cd ..
```

## ▶️ Cómo Ejecutar

### 🎯 **Orden de Ejecución Recomendado**

**IMPORTANTE:** Ejecuta los servicios en este orden específico:

### 1️⃣ **Iniciar Azurite** (Terminal 1)

```bash
# Desde el directorio raíz del proyecto
azurite --location azurite_data --debug azurite_log/azurite_debug.log
```

**✅ Verificar que Azurite esté funcionando:**
- Debe mostrar: `Azurite Blob service is successfully listening at http://127.0.0.1:10000`
- Debe mostrar: `Azurite Queue service is successfully listening at http://127.0.0.1:10001`
- Debe mostrar: `Azurite Table service is successfully listening at http://127.0.0.1:10002`

### 2️⃣ **Iniciar EchoApi** (Terminal 2)

```bash
# Desde el directorio EchoApi
cd EchoApi
dotnet run
```

**✅ Verificar que EchoApi esté funcionando:**
- Debe mostrar: `Now listening on: http://[::]:5000`
- Probar en navegador: `http://localhost:5000/say?text=Hola`

### 3️⃣ **Configurar ProcessorApp** (Terminal 3)

```bash
# Desde el directorio ProcessorApp
cd ProcessorApp

# Configurar variable de entorno
export ENDPOINT_URL="http://localhost:5000/say"

# Iniciar ProcessorApp
dotnet run
```

**✅ Verificar que ProcessorApp esté funcionando:**
- Debe mostrar: `[Processor] Cola vacía. Saliendo.` (si no hay mensajes)

### 4️⃣ **Enviar Mensaje con ReceiverApp** (Terminal 4)

```bash
# Desde el directorio ReceiverApp
cd ReceiverApp

# Enviar un mensaje de prueba
dotnet run -- "Hola, este es mi primer mensaje"
```

**✅ Verificar el flujo completo:**
- ReceiverApp debe mostrar: `[Receiver] Publicado en 'jobs': Hola, este es mi primer mensaje`
- ProcessorApp debe mostrar: `[Processor] Procesando: "Hola, este es mi primer mensaje"`
- ProcessorApp debe mostrar: `[Processor] Llamando: http://localhost:5000/say?text=Hola, este es mi primer mensaje`
- ProcessorApp debe mostrar la respuesta JSON de EchoApi

## 🧪 Pruebas del Sistema

### 🔬 **Pruebas Básicas**

#### **Prueba 1: Envío de Mensaje Simple**
```bash
# En ReceiverApp
dotnet run -- "Mensaje de prueba"
```

#### **Prueba 2: Múltiples Mensajes**
```bash
# Enviar varios mensajes
dotnet run -- "Primer mensaje"
dotnet run -- "Segundo mensaje"
dotnet run -- "Tercer mensaje"
```

#### **Prueba 3: Mensaje con Caracteres Especiales**
```bash
dotnet run -- "Mensaje con acentos: áéíóú ñ"
dotnet run -- "Mensaje con símbolos: @#$%^&*()"
```

### 🔬 **Pruebas Avanzadas**

#### **Prueba 4: Verificar API Directamente**
```bash
# Probar EchoApi directamente
curl "http://localhost:5000/say?text=Prueba directa"
```

#### **Prueba 5: Verificar Cola de Azurite**
```bash
# Verificar que los mensajes se procesaron
# Revisar logs de Azurite en azurite_log/azurite_debug.log
```

## 📁 Estructura del Proyecto

```
mini-processor/
├── 📁 EchoApi/                    # API de prueba
│   ├── 📄 Program.cs              # Código principal de la API
│   ├── 📄 EchoApi.csproj         # Configuración del proyecto
│   ├── 📄 appsettings.json       # Configuración de la aplicación
│   └── 📁 Properties/
│       └── 📄 launchSettings.json
├── 📁 ProcessorApp/              # Procesador de mensajes
│   ├── 📄 Program.cs             # Código principal del procesador
│   └── 📄 ProcessorApp.csproj    # Configuración del proyecto
├── 📁 ReceiverApp/               # Receptor de mensajes
│   ├── 📄 Program.cs             # Código principal del receptor
│   └── 📄 ReceiverApp.csproj     # Configuración del proyecto
├── 📁 azurite_data/              # Datos persistentes de Azurite
├── 📁 azurite_log/               # Logs de Azurite
├── 📄 reto.md                    # Especificaciones del reto
├── 📄 .gitignore                 # Archivos a ignorar en Git
└── 📄 README.md                  # Este archivo
```

## 🔧 Configuración Avanzada

### 📝 **Variables de Entorno**

#### **Para ReceiverApp:**
```bash
# Crear archivo .env en ReceiverApp/
AZURE_STORAGE_CONNECTION_STRING=UseDevelopmentStorage=true
QUEUE_NAME=jobs
```

#### **Para ProcessorApp:**
```bash
# Crear archivo .env en ProcessorApp/
AZURE_STORAGE_CONNECTION_STRING=UseDevelopmentStorage=true
QUEUE_NAME=jobs
ENDPOINT_URL=http://localhost:5000/say
POISON_THRESHOLD=5
```

### ⚙️ **Configuración de Azurite**

#### **Opciones Avanzadas:**
```bash
# Azurite con configuración personalizada
azurite \
  --location azurite_data \
  --debug azurite_log/azurite_debug.log \
  --blobHost 0.0.0.0 \
  --queueHost 0.0.0.0 \
  --tableHost 0.0.0.0 \
  --blobPort 10000 \
  --queuePort 10001 \
  --tablePort 10002
```

### 🔄 **Configuración de Reintentos**

#### **En ProcessorApp:**
- **Máximo reintentos:** 5 (configurable con `POISON_THRESHOLD`)
- **Backoff exponencial:** 2, 4, 8, 16, 32 segundos
- **Jitter:** +0-500ms aleatorio
- **Dead Letter Queue:** Automática después de 5 fallos

## 🐛 Solución de Problemas

### ❌ **Problema: "Connection refused (azurite:10001)"**

**Causa:** Azurite no está ejecutándose o no está accesible.

**Solución:**
```bash
# Verificar que Azurite esté corriendo
ps aux | grep azurite

# Reiniciar Azurite
azurite --location azurite_data --debug azurite_log/azurite_debug.log
```

### ❌ **Problema: "ENDPOINT_URL no está configurado"**

**Causa:** Variable de entorno no configurada.

**Solución:**
```bash
# Configurar variable de entorno
export ENDPOINT_URL="http://localhost:5000/say"

# O crear archivo .env en ProcessorApp/
echo "ENDPOINT_URL=http://localhost:5000/say" > ProcessorApp/.env
```

### ❌ **Problema: "No se pudo crear/verificar la cola 'jobs'"**

**Causa:** Azurite no está funcionando correctamente.

**Solución:**
```bash
# Verificar logs de Azurite
tail -f azurite_log/azurite_debug.log

# Reiniciar Azurite
pkill azurite
azurite --location azurite_data --debug azurite_log/azurite_debug.log
```

### ❌ **Problema: "EchoApi no responde"**

**Causa:** API no está ejecutándose o puerto ocupado.

**Solución:**
```bash
# Verificar que el puerto 5000 esté libre
netstat -an | grep 5000

# Reiniciar EchoApi
cd EchoApi
dotnet run
```

### ❌ **Problema: "Mensajes no se procesan"**

**Causa:** ProcessorApp no está ejecutándose o configuración incorrecta.

**Solución:**
```bash
# Verificar configuración
cd ProcessorApp
export ENDPOINT_URL="http://localhost:5000/say"
dotnet run
```

## 📚 Documentación Técnica

### 🔧 **Tecnologías Utilizadas**

- **.NET 8** - Framework principal
- **Azure.Storage.Queues** - Cliente de Azure Storage
- **DotNetEnv** - Manejo de variables de entorno
- **Azurite** - Simulador de Azure Storage
- **Node.js** - Runtime para Azurite

### 📊 **Flujo de Datos**

1. **Usuario** envía mensaje a ReceiverApp
2. **ReceiverApp** publica mensaje en cola `jobs`
3. **ProcessorApp** lee mensaje de la cola
4. **ProcessorApp** consulta EchoApi con el mensaje
5. **EchoApi** responde con JSON
6. **ProcessorApp** procesa respuesta y elimina mensaje
7. **Logs** se muestran en consola

### 🛡️ **Características de Seguridad**

- **Manejo de errores** robusto
- **Reintentos** con backoff exponencial
- **Dead Letter Queue** para mensajes problemáticos
- **Timeout** en conexiones HTTP
- **Jitter** para evitar race conditions

### 📈 **Métricas y Monitoreo**

- **Logs detallados** en cada componente
- **Contadores de reintentos** visibles
- **Tiempo de procesamiento** registrado
- **Estado de cola** monitoreado

---

## 🎉 ¡Listo para Usar!

Con estas instrucciones, deberías poder ejecutar el sistema completo sin problemas. Si encuentras algún issue, revisa la sección de [Solución de Problemas](#-solución-de-problemas) o consulta los logs de cada componente.

**¡Buena suerte con tu prueba técnica!** 🚀

