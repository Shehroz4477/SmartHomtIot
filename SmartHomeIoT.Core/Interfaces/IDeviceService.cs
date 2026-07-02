// File: SmartHomeIoT.Core/Interfaces/IDeviceService.cs

namespace SmartHomeIoT.Core.Interfaces;

using System.Collections.Generic;
using System.Threading.Tasks;
using SmartHomeIoT.Core.DTOs;
using SmartHomeIoT.Core.Entities;

/// <summary>
/// Interface for device management service
/// </summary>
public interface IDeviceService
{
    Task<Device> RegisterDeviceAsync(RegisterDeviceDto dto);
    Task<Device> GetByDeviceIdAsync(string deviceId);
    Task UpdateStatusAsync(string deviceId, DeviceStatus status);
    Task UpdateLastSeenAsync(string deviceId);
    Task<bool> SendCommandAsync(string deviceId, DeviceCommand command);
    Task<IEnumerable<Device>> GetAllDevicesAsync();
    Task<bool> DeleteDeviceAsync(string deviceId);
    Task<IEnumerable<Device>> GetOnlineDevicesAsync();
    Task<IEnumerable<Device>> GetDevicesByTypeAsync(DeviceType type);
}