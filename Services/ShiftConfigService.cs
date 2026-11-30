using System;
using System.Collections.Generic;
using System.Linq;
using MySql.Data.MySqlClient;
using CentralizedDashboard.Models;

using Microsoft.Extensions.Configuration;

namespace CentralizedDashboard.Services
{
    public class ShiftConfigService
    {
        private readonly string _connectionString;
        private List<ShiftConfiguration> _shiftConfigurations = new();
        private bool _isLoadedFromDatabase = false;

        public ShiftConfigService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=localhost;Port=3306;Database=monitoring_centralized_v2;User=root;Password=rootpassword;";
        }
        
        // Load shift configurations from database
        public void LoadShiftsFromDatabase()
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                connection.Open();
                
                var command = new MySqlCommand(
                    "SELECT id, shift_name, start_time, end_time, is_overtime FROM shift_configuration ORDER BY id", 
                    connection
                );
                
                using var reader = command.ExecuteReader();
                _shiftConfigurations.Clear();
                
                while (reader.Read())
                {
                    _shiftConfigurations.Add(new ShiftConfiguration
                    {
                        ShiftName = reader.GetString("shift_name"),
                        StartTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan("start_time")),
                        EndTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan("end_time"))
                    });
                }
                
                _isLoadedFromDatabase = true;
                Console.WriteLine($"✅ Loaded {_shiftConfigurations.Count} shifts from database");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Failed to load shifts from database: {ex.Message}");
                Console.WriteLine("📋 Using hardcoded shift configuration as fallback");
                InitializeDefaultShifts();
            }
        }
        
        // Get current shift based on real-time clock
        public string GetCurrentShift()
        {
            var now = DateTime.Now;
            var hour = now.Hour;
            var minute = now.Minute;
            
            // Check if today is Overtime Day (Saturday/Sunday)
            bool isOvertimeDay = IsOvertimeDay(now);
            
            if (isOvertimeDay)
            {
                // OVERTIME DAY SCHEDULE
                // Shift 1: 08:00-15:40
                if ((hour == 8 && minute >= 0) || (hour > 8 && hour < 15) || (hour == 15 && minute <= 40))
                {
                    return "S1";
                }
                // Shift 2: 15:41-23:10
                else if ((hour == 15 && minute >= 41) || (hour > 15 && hour < 23) || (hour == 23 && minute <= 10))
                {
                    return "S2";
                }
                // Shift 3: 23:11-07:59 (overnight)
                else
                {
                    return "S3";
                }
            }
            else
            {
                // NORMAL DAY SCHEDULE (Monday-Friday)
                // Shift 1: 07:56-17:00
                if ((hour == 7 && minute >= 56) || (hour > 7 && hour < 17) || (hour == 17 && minute == 0))
                {
                    return "S1";
                }
                // Shift 2: 17:01-00:25 (overnight)
                else if ((hour == 17 && minute >= 1) || (hour > 17 && hour <= 23) || (hour == 0 && minute <= 25))
                {
                    return "S2";
                }
                // Shift 3: 00:26-07:55
                else
                {
                    return "S3";
                }
            }
        }
        
        // Check if today is Overtime Day (Saturday or Sunday)
        private bool IsOvertimeDay(DateTime date)
        {
            return date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday;
        }
        
        // Get shift display name (without 'S' prefix)
        public string GetCurrentShiftDisplay()
        {
            return GetCurrentShift().Replace("S", "");
        }
        
        // Get shift info with details
        public ShiftInfo GetCurrentShiftInfo()
        {
            var shift = GetCurrentShift();
            var isOvertimeDay = IsOvertimeDay(DateTime.Now);
            
            return new ShiftInfo
            {
                ShiftCode = shift,
                ShiftNumber = shift.Replace("S", ""),
                IsOvertimeDay = isOvertimeDay,
                DayType = isOvertimeDay ? "Overtime Day" : "Normal Day"
            };
        }
        
        // Initialize default shift configurations
        public void InitializeDefaultShifts()
        {
            if (_shiftConfigurations.Count == 0)
            {
                _shiftConfigurations = new List<ShiftConfiguration>
                {
                    new ShiftConfiguration
                    {
                        ShiftName = "Shift 1",
                        StartTime = new TimeOnly(7, 56, 0),
                        EndTime = new TimeOnly(17, 0, 0)
                    },
                    new ShiftConfiguration
                    {
                        ShiftName = "Shift 2",
                        StartTime = new TimeOnly(17, 1, 0),
                        EndTime = new TimeOnly(0, 25, 0)
                    },
                    new ShiftConfiguration
                    {
                        ShiftName = "Shift 3",
                        StartTime = new TimeOnly(0, 26, 0),
                        EndTime = new TimeOnly(7, 55, 0)
                    },
                    new ShiftConfiguration
                    {
                        ShiftName = "Shift 1 (Overtime)",
                        StartTime = new TimeOnly(8, 0, 0),
                        EndTime = new TimeOnly(15, 40, 0)
                    },
                    new ShiftConfiguration
                    {
                        ShiftName = "Shift 2 (Overtime)",
                        StartTime = new TimeOnly(15, 41, 0),
                        EndTime = new TimeOnly(23, 10, 0)
                    },
                    new ShiftConfiguration
                    {
                        ShiftName = "Shift 3 (Overtime)",
                        StartTime = new TimeOnly(23, 11, 0),
                        EndTime = new TimeOnly(7, 59, 0)
                    }
                };
            }
        }
        
        // Get all shift configurations
        public List<ShiftConfiguration> GetAllShifts()
        {
            // Only load from database if not already loaded
            if (!_isLoadedFromDatabase && _shiftConfigurations.Count == 0)
            {
                LoadShiftsFromDatabase();
            }
            return _shiftConfigurations;
        }
        
        // Check if data is already loaded from database
        public bool IsLoadedFromDatabase()
        {
            return _isLoadedFromDatabase;
        }
        
        // Force reload from database
        public void ReloadFromDatabase()
        {
            _isLoadedFromDatabase = false;
            LoadShiftsFromDatabase();
        }
        
        // Save shift configuration to database
        public void SaveShiftConfiguration(ShiftConfiguration config)
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                connection.Open();
                
                var command = new MySqlCommand(
                    @"UPDATE shift_configuration 
                      SET start_time = @start_time, end_time = @end_time, updated_at = NOW() 
                      WHERE shift_name = @shift_name", 
                    connection
                );
                
                command.Parameters.AddWithValue("@shift_name", config.ShiftName);
                command.Parameters.AddWithValue("@start_time", config.StartTime.ToTimeSpan());
                command.Parameters.AddWithValue("@end_time", config.EndTime.ToTimeSpan());
                
                command.ExecuteNonQuery();
                
                // Update in-memory cache
                var existingConfig = _shiftConfigurations.Find(s => s.ShiftName == config.ShiftName);
                if (existingConfig != null)
                {
                    existingConfig.StartTime = config.StartTime;
                    existingConfig.EndTime = config.EndTime;
                }
                
                Console.WriteLine($"✅ Saved shift configuration: {config.ShiftName}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Failed to save shift configuration: {ex.Message}");
            }
        }
        
        // Get shift time range (start/end DateTime) for today by shift name in configuration
        public (DateTime start, DateTime end)? GetShiftTimeRangeToday(string shiftName)
        {
            if (_shiftConfigurations.Count == 0)
            {
                LoadShiftsFromDatabase();
            }

            // Cari shift dengan nama persis sama (mis. "Shift 1", "Shift 2", dll.)
            var shift = _shiftConfigurations.FirstOrDefault(s => s.ShiftName == shiftName);
            if (shift == null)
            {
                return null;
            }

            var now = DateTime.Now;
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            
            // Buat waktu mulai dan akhir untuk hari ini
            var startToday = today.Add(shift.StartTime.ToTimeSpan());
            var endToday = today.Add(shift.EndTime.ToTimeSpan());

            // Jika endTime lebih kecil atau sama dengan startTime, berarti shift melewati tengah malam
            if (endToday <= startToday)
            {
                endToday = endToday.AddDays(1);
            }

            // Jika waktu sekarang berada sebelum jam mulai shift hari ini,
            // kemungkinan kita masih dalam shift semalam yang belum selesai
            if (now < startToday)
            {
                // Cek shift dari kemarin
                var startYesterday = yesterday.Add(shift.StartTime.ToTimeSpan());
                var endYesterday = yesterday.Add(shift.EndTime.ToTimeSpan());
                
                if (endYesterday <= startYesterday)
                {
                    endYesterday = endYesterday.AddDays(1);
                }
                
                // Jika waktu sekarang masih dalam rentang shift kemarin
                if (now >= startYesterday && now < endYesterday)
                {
                    return (startYesterday, endYesterday);
                }
            }

            return (startToday, endToday);
        }
    }
    
    // Shift info model
    public class ShiftInfo
    {
        public string ShiftCode { get; set; } = string.Empty;
        public string ShiftNumber { get; set; } = string.Empty;
        public bool IsOvertimeDay { get; set; }
        public string DayType { get; set; } = string.Empty;
    }
}