using ClosedXML.Excel;
using System.Drawing;

namespace CentralizedDashboard.Services
{
    public class ExcelDetailService
    {
        public byte[] GenerateDetailReport(DateTime date, int shift, List<DetailRowData> processStops, List<DetailRowData> machineErrors, int totalAccumulation)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Detail Akumulasi");
            
            // Header Information
            worksheet.Cell("A1").Value = "DETAIL AKUMULASI REPORT";
            worksheet.Range("A1:D1").Merge();
            worksheet.Cell("A1").Style.Font.FontSize = 16;
            worksheet.Cell("A1").Style.Font.Bold = true;
            worksheet.Cell("A1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            
            worksheet.Cell("A2").Value = "Tanggal:";
            worksheet.Cell("B2").Value = date.ToString("dddd, dd/MM/yyyy", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
            worksheet.Cell("A3").Value = "Shift:";
            worksheet.Cell("B3").Value = shift;
            worksheet.Cell("A4").Value = "Total Akumulasi:";
            worksheet.Cell("B4").Value = FormatSecondsToTime(totalAccumulation);
            worksheet.Cell("B4").Style.Font.Bold = true;
            worksheet.Cell("B4").Style.Font.FontColor = XLColor.Red;
            worksheet.Cell("A5").Value = "Export Date:";
            worksheet.Cell("B5").Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            
            int currentRow = 7;
            
            // PROCESS STOP Section
            worksheet.Cell(currentRow, 1).Value = "PROCESS STOP";
            worksheet.Range(currentRow, 1, currentRow, 4).Merge();
            worksheet.Cell(currentRow, 1).Style.Font.FontSize = 14;
            worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
            worksheet.Cell(currentRow, 1).Style.Fill.BackgroundColor = XLColor.FromArgb(0, 112, 192);
            worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.White;
            currentRow++;
            
            // Process Stop Header
            worksheet.Cell(currentRow, 1).Value = "No";
            worksheet.Cell(currentRow, 2).Value = "Process Name";
            worksheet.Cell(currentRow, 3).Value = "Timer";
            worksheet.Cell(currentRow, 4).Value = "Status";
            
            var processHeaderRange = worksheet.Range(currentRow, 1, currentRow, 4);
            processHeaderRange.Style.Font.Bold = true;
            processHeaderRange.Style.Fill.BackgroundColor = XLColor.FromArgb(79, 129, 189);
            processHeaderRange.Style.Font.FontColor = XLColor.White;
            processHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            currentRow++;
            
            // Process Stop Data
            int processNo = 1;
            foreach (var item in processStops)
            {
                worksheet.Cell(currentRow, 1).Value = processNo++;
                worksheet.Cell(currentRow, 2).Value = item.Name;
                worksheet.Cell(currentRow, 3).Value = item.Timer;
                worksheet.Cell(currentRow, 4).Value = item.Status;
                
                // Alternating colors
                if (currentRow % 2 == 0)
                {
                    worksheet.Range(currentRow, 1, currentRow, 4).Style.Fill.BackgroundColor = XLColor.FromArgb(220, 230, 241);
                }
                
                // Center alignment
                worksheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(currentRow, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                
                // Status color
                if (item.Status == "Error")
                {
                    worksheet.Cell(currentRow, 4).Style.Font.FontColor = XLColor.Red;
                    worksheet.Cell(currentRow, 4).Style.Font.Bold = true;
                }
                else
                {
                    worksheet.Cell(currentRow, 4).Style.Font.FontColor = XLColor.Green;
                }
                
                currentRow++;
            }
            
            currentRow += 2; // Spacer
            
            // MACHINE ERROR Section
            worksheet.Cell(currentRow, 1).Value = "MACHINE ERROR";
            worksheet.Range(currentRow, 1, currentRow, 4).Merge();
            worksheet.Cell(currentRow, 1).Style.Font.FontSize = 14;
            worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
            worksheet.Cell(currentRow, 1).Style.Fill.BackgroundColor = XLColor.FromArgb(192, 0, 0);
            worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.White;
            currentRow++;
            
            // Machine Error Header
            worksheet.Cell(currentRow, 1).Value = "No";
            worksheet.Cell(currentRow, 2).Value = "Machine Name";
            worksheet.Cell(currentRow, 3).Value = "Timer";
            worksheet.Cell(currentRow, 4).Value = "Status";
            
            var machineHeaderRange = worksheet.Range(currentRow, 1, currentRow, 4);
            machineHeaderRange.Style.Font.Bold = true;
            machineHeaderRange.Style.Fill.BackgroundColor = XLColor.FromArgb(79, 129, 189);
            machineHeaderRange.Style.Font.FontColor = XLColor.White;
            machineHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            currentRow++;
            
            // Machine Error Data
            int machineNo = 1;
            foreach (var item in machineErrors)
            {
                worksheet.Cell(currentRow, 1).Value = machineNo++;
                worksheet.Cell(currentRow, 2).Value = item.Name;
                worksheet.Cell(currentRow, 3).Value = item.Timer;
                worksheet.Cell(currentRow, 4).Value = item.Status;
                
                // Alternating colors
                if (currentRow % 2 == 0)
                {
                    worksheet.Range(currentRow, 1, currentRow, 4).Style.Fill.BackgroundColor = XLColor.FromArgb(220, 230, 241);
                }
                
                // Center alignment
                worksheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(currentRow, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                
                // Status color
                if (item.Status == "Error")
                {
                    worksheet.Cell(currentRow, 4).Style.Font.FontColor = XLColor.Red;
                    worksheet.Cell(currentRow, 4).Style.Font.Bold = true;
                }
                else
                {
                    worksheet.Cell(currentRow, 4).Style.Font.FontColor = XLColor.Green;
                }
                
                currentRow++;
            }
            
            // Auto-fit columns
            worksheet.Columns(1, 4).AdjustToContents();
            worksheet.Column(1).Width = 8;  // No
            worksheet.Column(2).Width = 35; // Name
            worksheet.Column(3).Width = 15; // Timer
            worksheet.Column(4).Width = 12; // Status
            
            // Add borders to all data cells
            var allDataRange = worksheet.Range(7, 1, currentRow - 1, 4);
            allDataRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            allDataRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            allDataRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            allDataRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
        
        private string FormatSecondsToTime(int seconds)
        {
            if (seconds >= 3600)
            {
                int hours = seconds / 3600;
                int minutes = (seconds % 3600) / 60;
                int secs = seconds % 60;
                
                if (minutes > 0 && secs > 0)
                    return $"{hours}h {minutes}m {secs}s";
                else if (minutes > 0)
                    return $"{hours}h {minutes}m";
                else
                    return $"{hours}h";
            }
            else if (seconds >= 60)
            {
                int minutes = seconds / 60;
                int secs = seconds % 60;
                
                if (secs > 0)
                    return $"{minutes}m {secs}s";
                else
                    return $"{minutes}m";
            }
            else
            {
                return $"{seconds}s";
            }
        }
    }
    
    public class DetailRowData
    {
        public string Name { get; set; } = "";
        public string Timer { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
