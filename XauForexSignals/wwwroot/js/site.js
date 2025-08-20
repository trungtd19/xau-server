// XAUUSD Trading Signals - Main JavaScript

// Global variables
window.TradingSignals = {
    config: {
        refreshInterval: 30000, // 30 seconds
        chartUpdateInterval: 5000, // 5 seconds
        maxChartDataPoints: 100
    },
    data: {
        currentPrice: 0,
        signals: [],
        marketData: [],
        indicators: {}
    },
    charts: {},
    connections: {
        signalR: null
    }
};

// Utility functions
const Utils = {
    formatPrice: function(price, decimals = 2) {
        return new Intl.NumberFormat('en-US', {
            style: 'currency',
            currency: 'USD',
            minimumFractionDigits: decimals,
            maximumFractionDigits: decimals
        }).format(price);
    },

    formatDateTime: function(dateString) {
        const date = new Date(dateString);
        return date.toLocaleDateString() + ' ' + date.toLocaleTimeString('en-US', {
            hour: '2-digit',
            minute: '2-digit'
        });
    },

    formatTime: function(dateString) {
        return new Date(dateString).toLocaleTimeString('en-US', {
            hour: '2-digit',
            minute: '2-digit'
        });
    },

    formatPercent: function(value, decimals = 2) {
        return (value * 100).toFixed(decimals) + '%';
    },

    getSignalTypeIcon: function(type) {
        switch(type.toLowerCase()) {
            case 'buy': return '<i class="fas fa-arrow-up text-success"></i>';
            case 'sell': return '<i class="fas fa-arrow-down text-danger"></i>';
            case 'hold': return '<i class="fas fa-pause text-warning"></i>';
            default: return '<i class="fas fa-question text-muted"></i>';
        }
    },

    getStatusBadge: function(status) {
        const badges = {
            'Active': 'bg-primary',
            'Executed': 'bg-success',
            'Cancelled': 'bg-secondary',
            'StopLoss': 'bg-danger',
            'TakeProfit': 'bg-success',
            'Expired': 'bg-warning'
        };
        return `<span class="badge ${badges[status] || 'bg-secondary'}">${status}</span>`;
    },

    showNotification: function(type, title, message, duration = 5000) {
        // Create notification element
        const notification = $(`
            <div class="alert alert-${type} alert-dismissible fade show position-fixed" 
                 style="top: 20px; right: 20px; z-index: 9999; min-width: 300px;" role="alert">
                <strong>${title}:</strong> ${message}
                <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
            </div>
        `);

        // Add to page
        $('body').append(notification);

        // Auto remove
        setTimeout(function() {
            notification.fadeOut(function() {
                $(this).remove();
            });
        }, duration);
    },

    debounce: function(func, wait) {
        let timeout;
        return function executedFunction(...args) {
            const later = function() {
                clearTimeout(timeout);
                func(...args);
            };
            clearTimeout(timeout);
            timeout = setTimeout(later, wait);
        };
    },

    throttle: function(func, limit) {
        let inThrottle;
        return function() {
            const args = arguments;
            const context = this;
            if (!inThrottle) {
                func.apply(context, args);
                inThrottle = true;
                setTimeout(() => inThrottle = false, limit);
            }
        };
    }
};

// API Service
const APIService = {
    baseUrl: '/api',

    get: async function(endpoint) {
        try {
            const response = await fetch(`${this.baseUrl}${endpoint}`);
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            return await response.json();
        } catch (error) {
            console.error(`API GET Error (${endpoint}):`, error);
            throw error;
        }
    },

    post: async function(endpoint, data) {
        try {
            const response = await fetch(`${this.baseUrl}${endpoint}`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(data)
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            return await response.json();
        } catch (error) {
            console.error(`API POST Error (${endpoint}):`, error);
            throw error;
        }
    },

    put: async function(endpoint, data) {
        try {
            const response = await fetch(`${this.baseUrl}${endpoint}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(data)
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            return await response.json();
        } catch (error) {
            console.error(`API PUT Error (${endpoint}):`, error);
            throw error;
        }
    },

    delete: async function(endpoint) {
        try {
            const response = await fetch(`${this.baseUrl}${endpoint}`, {
                method: 'DELETE'
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            return await response.json();
        } catch (error) {
            console.error(`API DELETE Error (${endpoint}):`, error);
            throw error;
        }
    }
};

// Market Data Service
const MarketService = {
    async getLiveData(symbol = 'XAUUSD') {
        return await APIService.get(`/market/live?symbol=${symbol}`);
    },

    async getHistoricalData(symbol = 'XAUUSD', timeframe = 'M15', count = 100) {
        return await APIService.get(`/market/historical?symbol=${symbol}&timeframe=${timeframe}&count=${count}`);
    },

    async getConnectionStatus() {
        return await APIService.get('/market/status');
    },

    async connect() {
        return await APIService.post('/market/connect', {});
    },

    async disconnect() {
        return await APIService.post('/market/disconnect', {});
    }
};

// Signals Service
const SignalsService = {
    async getSignals(params = {}) {
        const query = new URLSearchParams(params).toString();
        return await APIService.get(`/signals?${query}`);
    },

    async getSignalStats() {
        return await APIService.get('/signals/stats');
    },

    async generateSignal(algorithm, config) {
        return await APIService.post('/signals/generate', { algorithm, config });
    },

    async updateSignalStatus(signalId, status) {
        return await APIService.put(`/signals/${signalId}/status`, status);
    },

    async deleteSignal(signalId) {
        return await APIService.delete(`/signals/${signalId}`);
    }
};

// Chart Manager
const ChartManager = {
    charts: {},

    createPriceChart: function(canvasId, data) {
        const ctx = document.getElementById(canvasId);
        if (!ctx) return null;

        const chart = new Chart(ctx, {
            type: 'line',
            data: {
                labels: data.map(d => Utils.formatTime(d.time)),
                datasets: [{
                    label: 'XAUUSD Price',
                    data: data.map(d => d.close),
                    borderColor: '#ffd700',
                    backgroundColor: 'rgba(255, 215, 0, 0.1)',
                    borderWidth: 2,
                    fill: true,
                    tension: 0.1
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                scales: {
                    y: {
                        beginAtZero: false,
                        grid: {
                            color: 'rgba(255, 255, 255, 0.1)'
                        },
                        ticks: {
                            callback: function(value) {
                                return Utils.formatPrice(value);
                            }
                        }
                    },
                    x: {
                        grid: {
                            color: 'rgba(255, 255, 255, 0.1)'
                        }
                    }
                },
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        callbacks: {
                            label: function(context) {
                                return `Price: ${Utils.formatPrice(context.parsed.y)}`;
                            }
                        }
                    }
                }
            }
        });

        this.charts[canvasId] = chart;
        return chart;
    },

    updateChart: function(canvasId, newData) {
        const chart = this.charts[canvasId];
        if (!chart) return;

        chart.data.labels = newData.map(d => Utils.formatTime(d.time));
        chart.data.datasets[0].data = newData.map(d => d.close);
        chart.update('none'); // No animation for better performance
    },

    destroyChart: function(canvasId) {
        if (this.charts[canvasId]) {
            this.charts[canvasId].destroy();
            delete this.charts[canvasId];
        }
    }
};

// SignalR Connection Manager
const SignalRManager = {
    connection: null,

    async initialize() {
        try {
            this.connection = new signalR.HubConnectionBuilder()
                .withUrl('/signalHub')
                .withAutomaticReconnect()
                .build();

            // Event handlers
            this.connection.on('NewSignal', this.onNewSignal);
            this.connection.on('MarketDataUpdate', this.onMarketDataUpdate);
            this.connection.on('ConnectionStatusUpdate', this.onConnectionStatusUpdate);

            // Connection events
            this.connection.onreconnecting(() => {
                console.log('SignalR: Reconnecting...');
                this.updateConnectionStatus('reconnecting');
            });

            this.connection.onreconnected(() => {
                console.log('SignalR: Reconnected');
                this.updateConnectionStatus('connected');
            });

            this.connection.onclose(() => {
                console.log('SignalR: Connection closed');
                this.updateConnectionStatus('disconnected');
            });

            await this.connection.start();
            console.log('SignalR: Connected successfully');
            this.updateConnectionStatus('connected');

        } catch (error) {
            console.error('SignalR: Connection failed', error);
            this.updateConnectionStatus('disconnected');
        }
    },

    onNewSignal: function(signal) {
        console.log('New signal received:', signal);
        Utils.showNotification('info', 'New Signal', 
            `${signal.type} signal generated with ${Utils.formatPercent(signal.confidence)} confidence`);
        
        // Trigger refresh of signals data
        if (typeof window.loadLatestSignals === 'function') {
            window.loadLatestSignals();
        }
        if (typeof window.loadSignalStats === 'function') {
            window.loadSignalStats();
        }
    },

    onMarketDataUpdate: function(data) {
        console.log('Market data update:', data);
        
        // Update current price display
        if (typeof window.updateMarketData === 'function') {
            window.updateMarketData(data);
        }
    },

    onConnectionStatusUpdate: function(status) {
        console.log('Connection status update:', status);
        
        // Update MT5 connection status display
        if (typeof window.updateConnectionStatus === 'function') {
            window.updateConnectionStatus(status);
        }
    },

    updateConnectionStatus: function(status) {
        const statusElement = $('#signalr-status');
        if (statusElement.length) {
            const statusText = status.charAt(0).toUpperCase() + status.slice(1);
            const statusClass = status === 'connected' ? 'text-success' : 
                              status === 'reconnecting' ? 'text-warning' : 'text-danger';
            
            statusElement.removeClass('text-success text-warning text-danger')
                        .addClass(statusClass)
                        .text(statusText);
        }
    },

    async disconnect() {
        if (this.connection) {
            await this.connection.stop();
            this.connection = null;
        }
    }
};

// Main application initialization
const App = {
    async initialize() {
        console.log('Initializing XAUUSD Trading Signals App...');

        try {
            // Initialize SignalR connection
            await SignalRManager.initialize();

            // Setup global error handling
            this.setupErrorHandling();

            // Initialize tooltips and popovers
            this.initializeBootstrapComponents();

            // Setup auto-refresh intervals
            this.setupAutoRefresh();

            console.log('App initialized successfully');

        } catch (error) {
            console.error('App initialization failed:', error);
            Utils.showNotification('danger', 'Initialization Error', 
                'Failed to initialize application. Some features may not work properly.');
        }
    },

    setupErrorHandling() {
        window.addEventListener('error', function(event) {
            console.error('Global error:', event.error);
        });

        window.addEventListener('unhandledrejection', function(event) {
            console.error('Unhandled promise rejection:', event.reason);
        });
    },

    initializeBootstrapComponents() {
        // Initialize tooltips
        const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        tooltipTriggerList.map(function (tooltipTriggerEl) {
            return new bootstrap.Tooltip(tooltipTriggerEl);
        });

        // Initialize popovers
        const popoverTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="popover"]'));
        popoverTriggerList.map(function (popoverTriggerEl) {
            return new bootstrap.Popover(popoverTriggerEl);
        });
    },

    setupAutoRefresh() {
        // Auto-refresh market data every 30 seconds
        setInterval(async () => {
            try {
                if (typeof window.loadMarketData === 'function') {
                    await window.loadMarketData();
                }
            } catch (error) {
                console.error('Auto-refresh market data failed:', error);
            }
        }, TradingSignals.config.refreshInterval);

        // Auto-refresh signal stats every minute
        setInterval(async () => {
            try {
                if (typeof window.loadSignalStats === 'function') {
                    await window.loadSignalStats();
                }
            } catch (error) {
                console.error('Auto-refresh signal stats failed:', error);
            }
        }, 60000);
    },

    cleanup() {
        // Clean up resources when page unloads
        Object.keys(ChartManager.charts).forEach(chartId => {
            ChartManager.destroyChart(chartId);
        });

        SignalRManager.disconnect();
    }
};

// Global functions for backward compatibility
window.Utils = Utils;
window.APIService = APIService;
window.MarketService = MarketService;
window.SignalsService = SignalsService;
window.ChartManager = ChartManager;
window.SignalRManager = SignalRManager;

// Initialize app when DOM is ready
$(document).ready(function() {
    App.initialize();
});

// Cleanup when page unloads
$(window).on('beforeunload', function() {
    App.cleanup();
});

// Export for modules if needed
if (typeof module !== 'undefined' && module.exports) {
    module.exports = {
        Utils,
        APIService,
        MarketService,
        SignalsService,
        ChartManager,
        SignalRManager,
        App
    };
}
