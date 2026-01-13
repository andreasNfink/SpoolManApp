using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HidSharp;

namespace SpoolManApp.Services;

public class DymoScaleService
{
    // Dymo M10 scale USB identifiers
    private const int DYMO_VENDOR_ID = 0x0922;  // Dymo Corporation
    private const int DYMO_M10_PRODUCT_ID = 0x8009;  // M10 Digital Scale

    /// <summary>
    /// Reads the current weight from the Dymo M10 scale.
    /// Returns weight in grams, or null if scale not found or reading failed.
    /// </summary>
    public async Task<double?> ReadWeightAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run<double?>(() =>
        {
            try
            {
                // Find the Dymo M10 scale
                var device = DeviceList.Local.GetHidDevices()
                    .FirstOrDefault(d => d.VendorID == DYMO_VENDOR_ID && d.ProductID == DYMO_M10_PRODUCT_ID);

                if (device == null)
                {
                    // Try to find any Dymo device
                    device = DeviceList.Local.GetHidDevices()
                        .FirstOrDefault(d => d.VendorID == DYMO_VENDOR_ID && 
                                           d.GetMaxInputReportLength() > 0);
                }

                if (device == null)
                    return (double?)null;

                // Open the device
                if (!device.TryOpen(out var stream))
                    return (double?)null;

                using (stream)
                {
                    // Read data from the scale
                    var buffer = new byte[device.GetMaxInputReportLength()];
                    stream.ReadTimeout = 2000; // 2 second timeout

                    var bytesRead = stream.Read(buffer, 0, buffer.Length);

                    if (bytesRead < 5)
                        return (double?)null;

                    // Dymo M10 HID report format (6 bytes):
                    // Byte 0: Report ID (0x03)
                    // Byte 1: Status (0x04 = stable, 0x02 = motion, 0x05 = negative/under zero)
                    // Byte 2: Unit (0x02 = grams, 0x0B = ounces for Dymo M10)
                    // Byte 3: Scaling exponent (signed byte, typically 0 or -1)
                    // Byte 4-5: Weight data (little-endian 16-bit unsigned integer)

                    var unit = buffer[2];
                    var scaling = (sbyte)buffer[3];

                    // Read weight as 16-bit little-endian unsigned integer
                    var rawWeight = buffer[4] | (buffer[5] << 8);

                    // Apply scaling exponent
                    double weight = rawWeight * Math.Pow(10, scaling);

                    // Convert to grams if in ounces
                    // Dymo M10: 0x02 = grams, 0x0B = ounces
                    if (unit == 0x0B) // ounces
                        weight *= 28.3495; // Convert oz to grams

                    return weight;
                }
            }
            catch (Exception)
            {
                return (double?)null;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Checks if a Dymo scale is connected.
    /// </summary>
    public bool IsScaleConnected()
    {
        try
        {
            var device = DeviceList.Local.GetHidDevices()
                .FirstOrDefault(d => d.VendorID == DYMO_VENDOR_ID && d.ProductID == DYMO_M10_PRODUCT_ID);

            if (device != null)
                return true;

            // Check for any Dymo USB device
            device = DeviceList.Local.GetHidDevices()
                .FirstOrDefault(d => d.VendorID == DYMO_VENDOR_ID && 
                                   d.GetMaxInputReportLength() > 0);

            return device != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gets information about connected scale devices (for debugging).
    /// </summary>
    public string GetScaleInfo()
    {
        try
        {
            var devices = DeviceList.Local.GetHidDevices()
                .Where(d => d.VendorID == DYMO_VENDOR_ID)
                .ToList();

            if (!devices.Any())
                return "No Dymo devices found";

            var info = string.Join("\n", devices.Select(d =>
                $"VID: 0x{d.VendorID:X4}, PID: 0x{d.ProductID:X4}, " +
                $"Name: {d.GetProductName()}"));

            return info;
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }
}
