# SmartHomeIoT

A production-ready IoT backend built with .NET 8 and MQTT, featuring device management, real-time telemetry processing, and a simulated ESP32 client for testing without physical hardware.

## 🚀 Features

- **Device Management**: Register, update, and delete IoT devices
- **MQTT Integration**: Real-time communication with ESP32 devices
- **Telemetry Processing**: Store and retrieve sensor data
- **Device Simulator**: Test without physical hardware
- **RESTful API**: Full CRUD operations with Swagger documentation
- **Entity Framework Core**: SQL Server database with code-first migrations
- **Health Checks**: Monitor API and MQTT broker status
- **Rate Limiting**: API protection against abuse

## 🛠️ Technology Stack

- **.NET 8** - Latest LTS version
- **MQTTnet** - MQTT client library
- **Entity Framework Core 8** - ORM for database operations
- **SQL Server** - Database (LocalDB/SSMS)
- **Swagger/OpenAPI** - API documentation
- **Mosquitto** - MQTT broker

## 📁 Project Structure

SmartHomeIoT/
├── SmartHomeIoT.Core/ # Domain models, interfaces, DTOs
├── SmartHomeIoT.Infrastructure/ # Data access, MQTT, services
├── SmartHomeIoT.API/ # Web API controllers, middleware
└── SmartHomeIoT.DeviceSimulator/# ESP32 device simulator


## 🚦 Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server (LocalDB or SSMS)
- Mosquitto MQTT Broker

### Installation

1. Clone the repository
```bash
git clone https://github.com/YOUR_USERNAME/SmartHomeIoT.git
cd SmartHomeIoT
```

2. Restore dependencies
```bash
dotnet restore
```

3. Update database
```bash
dotnet ef database update --project SmartHomeIoT.Infrastructure --startup-project SmartHomeIoT.API
```

4. Run the API
```bash
dotnet run --project SmartHomeIoT.API
```

5. Run the device simulator
```bash
dotnet run --project SmartHomeIoT.DeviceSimulator
```
