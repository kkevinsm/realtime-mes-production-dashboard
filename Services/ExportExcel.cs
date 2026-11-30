using ClosedXML.Excel;
using System.Drawing;

namespace CentralizedDashboard.Services
{
    public class ExcelService
    {
        public byte[] GenerateTableReport(DateTime startDate, DateTime endDate, List<ExcelRowData> data)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Table Summary");
            
            // Header Information
            worksheet.Cell("A1").Value = "TABLE SUMMARY REPORT";
            worksheet.Range("A1:F1").Merge();
            worksheet.Cell("A1").Style.Font.FontSize = 16;
            worksheet.Cell("A1").Style.Font.Bold = true;
            worksheet.Cell("A1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            
            worksheet.Cell("A2").Value = "Period:";
            worksheet.Cell("B2").Value = $"{startDate:dd/MM/yyyy} - {endDate:dd/MM/yyyy}";
            worksheet.Cell("A3").Value = "Export Date:";
            worksheet.Cell("B3").Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            
            // Table Header (Row 5)
            int headerRow = 5;
            worksheet.Cell(headerRow, 1).Value = "DAY";
            worksheet.Cell(headerRow, 2).Value = "DATE";
            worksheet.Cell(headerRow, 3).Value = "SHIFT 1";
            worksheet.Cell(headerRow, 4).Value = "SHIFT 2";
            worksheet.Cell(headerRow, 5).Value = "SHIFT 3";
            worksheet.Cell(headerRow, 6).Value = "TOTAL";
            
            // Style header
            var headerRange = worksheet.Range(headerRow, 1, headerRow, 6);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(79, 129, 189);
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            
            // Data rows
            int row = headerRow + 1;
            foreach (var item in data)
            {
                worksheet.Cell(row, 1).Value = item.Day;
                worksheet.Cell(row, 2).Value = item.Date;
                worksheet.Cell(row, 3).Value = item.Shift1;
                worksheet.Cell(row, 4).Value = item.Shift2;
                worksheet.Cell(row, 5).Value = item.Shift3;
                worksheet.Cell(row, 6).Value = item.Total;
                
                // Alternating row colors
                if (row % 2 == 0)
                {
                    worksheet.Range(row, 1, row, 6).Style.Fill.BackgroundColor = XLColor.FromArgb(220, 230, 241);
                }
                
                // Center alignment untuk kolom waktu
                worksheet.Range(row, 3, row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                
                row++;
            }
            
            // Summary row
            worksheet.Cell(row, 1).Value = "GRAND TOTAL";
            worksheet.Range(row, 1, row, 2).Merge();
            
            // Format summary as time
            worksheet.Cell(row, 3).Value = FormatSecondsToTime(data.Sum(d => ParseTimeToSeconds(d.Shift1)));
            worksheet.Cell(row, 4).Value = FormatSecondsToTime(data.Sum(d => ParseTimeToSeconds(d.Shift2)));
            worksheet.Cell(row, 5).Value = FormatSecondsToTime(data.Sum(d => ParseTimeToSeconds(d.Shift3)));
            worksheet.Cell(row, 6).Value = FormatSecondsToTime(data.Sum(d => ParseTimeToSeconds(d.Total)));
            
            var summaryRange = worksheet.Range(row, 1, row, 6);
            summaryRange.Style.Font.Bold = true;
            summaryRange.Style.Fill.BackgroundColor = XLColor.FromArgb(155, 194, 230);
            summaryRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            
            // Auto-fit columns
            worksheet.Columns(1, 6).AdjustToContents();
            worksheet.Column(1).Width = 15; // DAY
            worksheet.Column(2).Width = 15; // DATE
            worksheet.Column(3).Width = 12; // SHIFT 1
            worksheet.Column(4).Width = 12; // SHIFT 2
            worksheet.Column(5).Width = 12; // SHIFT 3
            worksheet.Column(6).Width = 12; // TOTAL
            
            // Add borders to all cells
            var allCells = worksheet.Range(headerRow, 1, row, 6);
            allCells.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            allCells.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            allCells.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            allCells.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
        
        private int ParseTimeToSeconds(string timeStr)
        {
            int totalSeconds = 0;
            
            var parts = timeStr.Split(' ');
            foreach (var part in parts)
            {
                if (part.EndsWith("h"))
                {
                    if (int.TryParse(part.Replace("h", ""), out int hours))
                        totalSeconds += hours * 3600;
                }
                else if (part.EndsWith("m"))
                {
                    if (int.TryParse(part.Replace("m", ""), out int minutes))
                        totalSeconds += minutes * 60;
                }
                else if (part.EndsWith("s"))
                {
                    if (int.TryParse(part.Replace("s", ""), out int seconds))
                        totalSeconds += seconds;
                }
            }
            
            return totalSeconds;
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
    
    public class ExcelRowData
    {
        public string Day { get; set; } = "";
        public string Date { get; set; } = "";
        public string Shift1 { get; set; } = "";
        public string Shift2 { get; set; } = "";
        public string Shift3 { get; set; } = "";
        public string Total { get; set; } = "";
    }
}