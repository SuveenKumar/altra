using KiteConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO.Pipelines;
using System.Net;
using System.Net.Http;
using System.Numerics;
using System.Text.Json;
using System.Transactions;
using System.Windows;
using System.Windows.Markup;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace altra.BE.Managers
{
    public class OrderManager
    {
        public List<Instrument> AvailableScrips = new List<Instrument>();
        public Kite _kite;
        private ILogger<OrderManager> _logger;
        private Ticker ticker;
        public EventHandler ServerConnected;
        public EventHandler ServerDisconnected;
        public Action<int, string> IndexUpdated;

        //private ObservableCollection<StockItem> _selectedStocks;

        public OrderManager(Kite kite, ILogger<OrderManager> logger, UserSession userSession)
        {
            _kite = kite;
            _logger = logger;
            var instruments = _kite.GetInstruments(Constants.Exchange.NSE);

            foreach (var inst in instruments) 
            {
                if (TradingConstants.NIFTY100.Contains(inst.TradingSymbol))
                {
                    AvailableScrips.Add(inst);
                }
            }
            userSession.AccessTokenChanged += InitTicker;
        }

        private void InitTicker(object obj, string accessToken)
        {
            ticker?.OnReconnect -= OnReconnect;
            ticker?.OnNoReconnect -= OnNoReconnect;
            ticker?.OnError -= OnError;
            ticker?.OnClose -= OnClose;
            ticker?.OnConnect -= OnConnect;
            ticker?.OnOrderUpdate -= OnOrderUpdate;
            ticker?.Close();

            if (accessToken != null)
            {
                ticker = new Ticker(TradingConstants.APIKEY, accessToken);

                //ticker.OnTick -= OnTick;

                //ticker.OnTick += OnTick;
                ticker.OnReconnect += OnReconnect;
                ticker.OnNoReconnect += OnNoReconnect;
                ticker.OnError += OnError;
                ticker.OnClose += OnClose;
                ticker.OnConnect += OnConnect;
                ticker.OnOrderUpdate += OnOrderUpdate;

                ticker.EnableReconnect(Interval: 5, Retries: 50);
                ticker.Connect();
            }

            //// Subscribing to NIFTY50 and setting mode to LTP
            //foreach (Instrument instrument in AvailableScrips) 
            //{
            //    ticker.Subscribe(Tokens: new UInt32[] { instrument.InstrumentToken });
            //    ticker.SetMode(Tokens: new UInt32[] { instrument.InstrumentToken }, Mode: Constants.MODE_LTP);
            //}
        }

        private void OnConnect()
        {
            _logger.LogInformation($"Connected ticker");
        }

        private void OnClose()
        {
            _logger.LogInformation($"Closed ticker");
        }

        private void OnError(string Message)
        {
            //_logger.LogInformation($"Error: " + Message);
        }

        private void OnNoReconnect()
        {
            _logger.LogInformation($"Not reconnecting");
        }

        private void OnReconnect()
        {
            _logger.LogInformation($"Reconnecting");
        }

        private void OnTick(Tick TickData)
        {
            _logger.LogInformation($"Tick " + Utils.JsonSerialize(TickData));
        }

        private void OnOrderUpdate(Order orderData)
        {
            _logger.LogInformation($"OrderUpdate " + Utils.JsonSerialize(orderData));
            if (orderData.Status != "COMPLETE")
            {
                return;
            }
            if (orderData.AveragePrice == 0)
            {
                return;
            }
            int quantity = (int)((orderData.Quantity + 1) / 2);
            if (orderData.TransactionType == Constants.Transaction.Buy)
            {
                PlaceNormalOrder(orderData.Tradingsymbol, quantity, Math.Round(1.01m * orderData.AveragePrice, 1), Constants.Transaction.Sell);
                PlaceNormalOrder(orderData.Tradingsymbol, (int)(orderData.Quantity - quantity), Math.Round(1.015m * orderData.AveragePrice, 1), Constants.Transaction.Sell);
            }
            else
            {

                PlaceNormalOrder(orderData.Tradingsymbol, quantity, Math.Round(0.99m * orderData.AveragePrice, 1), Constants.Transaction.Buy);
                PlaceNormalOrder(orderData.Tradingsymbol, (int)(orderData.Quantity - quantity), Math.Round(0.985m * orderData.AveragePrice, 1), Constants.Transaction.Buy);
            }
        }

        public string PlaceOpenOrder(string symbol, int quantity, decimal buy, decimal sell)
        {
            return buy != 0 ? PlaceGTTOrder(symbol, quantity, buy, Constants.Transaction.Buy) : PlaceGTTOrder(symbol, quantity, sell, Constants.Transaction.Sell);
        }

        public object PlaceMarketOrder(string symbol, int quantity, decimal buy, decimal sell)
        {
            return buy != 0 ? PlaceNormalOrder(symbol, quantity, buy, Constants.Transaction.Buy) : PlaceNormalOrder(symbol, quantity, sell, Constants.Transaction.Sell);
        }

        public object PlaceAfterMarketOrder(string symbol, int quantity, decimal buy, decimal sell)
        {
            return buy != 0 ? PlaceAMOOrder(symbol, quantity, buy, Constants.Transaction.Buy) : PlaceAMOOrder(symbol, quantity, sell, Constants.Transaction.Sell);
        }

        private string PlaceNormalOrder(string symbol, int quantity, decimal price, string type)
        {
            try
            {
                var placeOrderResponse = _kite.PlaceOrder(
                     Exchange: Constants.Exchange.NSE,
                     TradingSymbol: symbol,
                     TransactionType: type,
                     Quantity: quantity,
                     Price: price,
                     OrderType: Constants.OrderType.Limit,
                     Product: Constants.Product.CNC,
                     Validity:Constants.Validity.Day
                     );

                var status = placeOrderResponse.OrderId;

                _logger.LogInformation($"Placing Normal Order {type} order for {symbol} at price {price} got {status}");
                return status;
            }
            catch (Exception e)
            {
                _logger.LogInformation(e.Message);
                return e.Message;
            }
        } 
        private string PlaceAMOOrder(string symbol, int quantity, decimal price, string type)
        {
            try
            {
                var placeOrderResponse = _kite.PlaceOrder(
                     Exchange: Constants.Exchange.NSE,
                     TradingSymbol: symbol,
                     TransactionType: type,
                     Quantity: quantity,
                     Price: price,
                     OrderType: Constants.OrderType.Limit,
                     Product: Constants.Product.CNC,
                     Validity: Constants.Validity.Day,
                     Variety: Constants.Variety.AMO
                     );

                var status = placeOrderResponse.OrderId;

                _logger.LogInformation($"Placing AMO Order {type} order for {symbol} at price {price} got {status}");
                return status;
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }
        public void CancelAllGTTOrders()
        {
            foreach (var gtt in _kite.GetGTTs())
            {
                try 
                {
                    var gttCancelResponse = _kite.CancelGTT(gtt.Id);
                    _logger.LogInformation(Utils.JsonSerialize(gttCancelResponse));
                }
                catch { }               
            }
        }

        private string PlaceGTTOrder(string symbol, int quantity, decimal price, string type)
        {
            try
            {
                string instrumentToken = $"NSE:{symbol}";//InstrumentToken format = "Exchange:Symbol"
                var ltp = type == Constants.Transaction.Buy ? 1.005m * price : 0.995m * price;

                GTTParams gttParams = new GTTParams
                {
                    TriggerType = Constants.GTT.Trigger.Single,
                    Exchange = "NSE",
                    TradingSymbol = symbol,
                    LastPrice = ltp,
                    TriggerPrices = new List<decimal>() { price },
                    Orders = new List<GTTOrderParams>
                    {
                        new GTTOrderParams
                        {
                            OrderType = Constants.OrderType.Limit,
                            Price = price,
                            Product = Constants.Product.CNC,
                            TransactionType = type,
                            Quantity = quantity
                        }
                    }
                };

                var placeGTTResponse = _kite.PlaceGTT(gttParams);
                var status = placeGTTResponse["status"];

                _logger.LogInformation($"Placing GTT {type} order for {symbol} with ltp: {ltp} at price {price} got {status}");
                return status;
            }
            catch (Exception e)
            {
                //Logger.Log($"FAILED Placing reverse GTT {type} order for {symbol} because {e.Message}");
                return e.Message;
            }
        }
    }
}
