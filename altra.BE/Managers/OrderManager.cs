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

        public OrderManager(Kite kite, ILogger<OrderManager> logger)
        {
            _kite = kite;
            _logger = logger;
        }

        public string PlaceOpenOrder(string symbol, int quantity, decimal buy, decimal sell)
        {
            return buy != 0 ? PlaceGTTOrder(symbol, quantity, buy, Constants.TRANSACTION_TYPE_BUY) : PlaceGTTOrder(symbol, quantity, sell, Constants.TRANSACTION_TYPE_SELL);
        }

        public object PlaceMarketOrder(string symbol, int quantity, decimal buy, decimal sell)
        {
            return buy != 0 ? PlaceNormalOrder(symbol, quantity, buy, Constants.TRANSACTION_TYPE_BUY) : PlaceNormalOrder(symbol, quantity, sell, Constants.TRANSACTION_TYPE_SELL);
        }

        public object PlaceAfterMarketOrder(string symbol, int quantity, decimal buy, decimal sell)
        {
            return buy != 0 ? PlaceAMOOrder(symbol, quantity, buy, Constants.TRANSACTION_TYPE_BUY) : PlaceAMOOrder(symbol, quantity, sell, Constants.TRANSACTION_TYPE_SELL);
        }

        private string PlaceNormalOrder(string symbol, int quantity, decimal price, string type)
        {
            try
            {
                var placeOrderResponse = _kite.PlaceOrder(
                     Exchange: Constants.EXCHANGE_NSE,
                     TradingSymbol: symbol,
                     TransactionType: type,
                     Quantity: quantity,
                     Price: price,
                     OrderType: Constants.ORDER_TYPE_LIMIT,
                     Product: Constants.PRODUCT_CNC,
                     Validity:Constants.VALIDITY_DAY
                     );

                var status = placeOrderResponse["status"];

                _logger.LogInformation($"Placing Normal Order {type} order for {symbol} at price {price} got {status}");
                return status;
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }
        private string PlaceAMOOrder(string symbol, int quantity, decimal price, string type)
        {
            try
            {
                var placeOrderResponse = _kite.PlaceOrder(
                     Exchange: Constants.EXCHANGE_NSE,
                     TradingSymbol: symbol,
                     TransactionType: type,
                     Quantity: quantity,
                     Price: price,
                     OrderType: Constants.ORDER_TYPE_LIMIT,
                     Product: Constants.PRODUCT_CNC,
                     Validity: Constants.VALIDITY_DAY,
                     Variety: Constants.VARIETY_AMO
                     );

                var status = placeOrderResponse["status"];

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
                var ltp = type == Constants.TRANSACTION_TYPE_BUY ? 1.005m * price : 0.995m * price;

                GTTParams gttParams = new GTTParams
                {
                    TriggerType = Constants.GTT_TRIGGER_SINGLE,
                    Exchange = "NSE",
                    TradingSymbol = symbol,
                    LastPrice = ltp,
                    TriggerPrices = new List<decimal>() { price },
                    Orders = new List<GTTOrderParams>
                    {
                        new GTTOrderParams
                        {
                            OrderType = Constants.ORDER_TYPE_LIMIT,
                            Price = price,
                            Product = Constants.PRODUCT_CNC,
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
