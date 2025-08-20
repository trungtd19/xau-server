# 🌟 XAUUSD Forex Trading Signals - .NET Core MVC

Ứng dụng web MVC để nghiên cứu và phân tích tín hiệu trading cặp XAUUSD từ dữ liệu MQL5.

## 🚀 Tính năng chính

- 📊 **Dashboard Trading Real-time** - Hiển thị giá XAUUSD live
- 🔍 **5 Thuật toán Phân tích** - MA Crossover, Breakout, Bollinger-RSI, Fibonacci, Regime Switching  
- 📈 **Biểu đồ Interactive** - Chart.js với candlestick và indicators
- 🔔 **Tín hiệu Real-time** - SignalR WebSocket notifications
- 📱 **Responsive Design** - Bootstrap 5 UI
- 🗄️ **Entity Framework** - Lưu trữ dữ liệu lịch sử
- 🧪 **Backtesting** - Test chiến lược với dữ liệu lịch sử

## 🛠️ Công nghệ sử dụng

- **.NET 8.0** - Framework chính
- **ASP.NET Core MVC** - Web framework
- **Entity Framework Core** - ORM
- **SignalR** - Real-time communication
- **Chart.js** - Biểu đồ trading
- **Bootstrap 5** - UI Framework
- **MQL5 WebAPI** - Nguồn dữ liệu forex

## 📋 Yêu cầu hệ thống

1. **.NET 8.0 SDK** (https://dotnet.microsoft.com/download)
2. **Visual Studio 2022** hoặc **VS Code**
3. **SQL Server** (LocalDB cho development)
4. **MetaTrader 5** (cho dữ liệu real-time)

## 🚀 Cài đặt

### Bước 1: Cài đặt .NET 8.0 SDK
```bash
# Tải từ: https://dotnet.microsoft.com/download/dotnet/8.0
# Hoặc sử dụng Winget:
winget install Microsoft.DotNet.SDK.8
```

### Bước 2: Tạo project
```bash
cd XauForexSignals
dotnet new mvc
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Microsoft.AspNetCore.SignalR
dotnet add package Newtonsoft.Json
dotnet add package System.Net.WebSockets
```

### Bước 3: Chạy ứng dụng
```bash
dotnet run
```

## 🎯 Cấu trúc Project

```
XauForexSignals/
├── Controllers/          # MVC Controllers
├── Models/              # Data Models & ViewModels
├── Views/               # Razor Views
├── Services/            # Business Logic
├── Hubs/                # SignalR Hubs
├── Data/                # Entity Framework Context
├── wwwroot/             # Static files (CSS, JS, Images)
└── appsettings.json     # Configuration
```

## 📊 API Endpoints

- `GET /` - Dashboard tổng quan
- `GET /Trading/Signals` - Trang tín hiệu trading
- `GET /Trading/Chart` - Biểu đồ XAUUSD
- `GET /Analytics/Backtest` - Backtesting tool
- `GET /api/signals/current` - API lấy tín hiệu hiện tại
- `GET /api/price/xauusd` - API giá XAUUSD real-time
