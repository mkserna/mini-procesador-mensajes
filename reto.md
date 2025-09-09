## 🧪 Desafío Técnico: "Mini Procesador de Mensajes"

### 💡 Contexto

Imagina que estás construyendo un pequeño sistema que simula un flujo común en aplicaciones modernas: alguien envía un mensaje a una **cola**, y otro componente lo **procesa** y consulta una **API externa** para completar el trabajo. Este patrón de arquitectura se llama: Receiver/Processor

Vamos a simular todo **en ambiente local**, sin necesidad de una cuenta en Azure, usando **Azurite**, **.NET** y **WSL**.

---

## 🎯 Objetivo General

Construir un entorno local donde:

1. Una **aplicación en C#** actúe como **Receiver** (agregue mensajes a una cola de Azure Storage).
2. Otra **aplicación en C#** actúe como **Processor** (lea esos mensajes de la cola y consulte un endpoint HTTP usando una variable de entorno).
3. El resultado del procesamiento se imprima por consola.

---

## 🪜 Pasos del Reto

### ✅ Paso 1: Configurar el Entorno en WSL

**Objetivo:** Tener un ambiente de desarrollo funcional con:

* WSL 2 (Ubuntu recomendado)
* .NET 8 SDK
* Azurite (simulador local de Azure Storage)
* Docker (opcional)

**Requisitos:**

* WSL funcionando en tu sistema [Guía oficial](https://learn.microsoft.com/en-us/windows/wsl/install)
* .NET instalado en Linux:
  👉 [Instalar .NET en Ubuntu](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu)
* Azurite instalado:

  ```bash
  npm install -g azurite
  ```

**Validación del paso:**

* Mostrar en consola que .NET y Azurite están instalados:

  ```bash
  dotnet --version
  azurite --version
  ```

---

### ✅ Paso 2: Iniciar Azurite y crear la cola

**Objetivo:** Tener un simulador local de Azure Storage corriendo, con una cola llamada `jobs`.

**Instrucciones:**

1. Crear un directorio para Azurite:

   ```bash
   mkdir -p ~/azurite_data
   ```

2. Iniciar Azurite:

   ```bash
   azurite --location ~/azurite_data --debug ~/azurite_debug.log
   ```

3. [Opcional] Usar una herramienta como **Storage Explorer** o código para crear la cola `jobs`.

   👉 Opcional: [Instalar Storage Explorer](https://learn.microsoft.com/en-us/azure/storage/common/storage-explorer)

**Validación del paso:**

* Mostrar que la cola `jobs` existe (con Storage Explorer o consola de debug).

---

### ✅ Paso 3: Aplicación Receiver – Publicar mensaje

**Objetivo:** Crear una app .NET Console que reciba por consola un texto y lo publique en la cola `jobs`.

**Instrucciones:**

1. Crear el proyecto:

   ```bash
   dotnet new console -n ReceiverApp
   cd ReceiverApp
   ```

2. Agregar paquete:

   ```bash
   dotnet add package Azure.Storage.Queues
   ```

3. Usar la siguiente cadena de conexión:

   ```plaintext
   UseDevelopmentStorage=true
   ```

4. Crear la cola si no existe y enviar el mensaje.

📘 [Ejemplo de uso de Azure Queue en C#](https://learn.microsoft.com/en-us/azure/storage/queues/storage-dotnet-how-to-use-queues?tabs=dotnet)

**Validación del paso:**

* Ejecutar:

  ```bash
  dotnet run -- "Hola, soy un mensaje"
  ```

* Confirmar que el mensaje fue publicado en `jobs`.

---

### ✅ Paso 4: Aplicación Processor – Leer mensaje y consumir endpoint

**Objetivo:** Crear otra app Console que lea mensajes de la cola y consulte un endpoint con el contenido del mensaje.

**Instrucciones:**

1. Crear el proyecto:

   ```bash
   dotnet new console -n ProcessorApp
   cd ProcessorApp
   ```

2. Agregar paquetes:

   ```bash
   dotnet add package Azure.Storage.Queues
   ```

3. Obtener el mensaje desde la cola.

4. Leer una variable de entorno llamada `ENDPOINT_URL`.

5. Hacer un `GET` a ese endpoint, agregando el texto del mensaje como parámetro `text`.

6. Imprimir el resultado por consola.

**Ejemplo:**
Si el mensaje es `Hola` y `ENDPOINT_URL=http://dummyapi.io/say`, entonces llamar a:
`http://dummyapi.io/say?text=Hola`

(Puedes usar [https://webhook.site](https://webhook.site/) o [https://httpbin.org/get](https://httpbin.org/get) para pruebas)

**Validación del paso:**

* Exportar la variable:

  ```bash
  export ENDPOINT_URL="https://httpbin.org/get"
  ```

* Ejecutar:

  ```bash
  dotnet run
  ```

* La consola debería imprimir el contenido de la respuesta HTTP.

---

## 🧠 Nivel Bonus 

Reflexiona sobre las siguientes preguntas

* ¿Puedes configurar un **Dockerfile** para correr Azurite?
* ¿Puedes usar variables de entorno desde un archivo `.env`?
* ¿Puedes agregar manejo de errores si la cola no está disponible?
* ¿Puedes agregar retry si falla la consulta?

---
