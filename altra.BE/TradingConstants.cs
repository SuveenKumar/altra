using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace altra.BE
{

    internal static class TradingConstants
    {
        public static readonly string APIKEY =
        Environment.GetEnvironmentVariable("KITE_API_KEY")
        ?? throw new InvalidOperationException("KITE_API_KEY is missing");

        public static readonly string APISECRET =
            Environment.GetEnvironmentVariable("KITE_API_SECRET")
            ?? throw new InvalidOperationException("KITE_API_SECRET is missing");

        public static readonly decimal DefaultFactor = 1.011m;
        public static readonly int DefaultSum = 5000;

        public static readonly string[] NIFTY100 = {"",
    "ABB", "ADANIENSOL", "ADANIENT", "ADANIGREEN", "ADANIPORTS", "ADANIPOWER", "ATGL",
    "AMBUJACEM", "APOLLOHOSP", "ASIANPAINT", "DMART", "AXISBANK", "BAJAJ-AUTO",
    "BAJFINANCE", "BAJAJFINSV", "BAJAJHLDNG", "BANKBARODA", "BEL", "BHEL", "BPCL",
    "BHARTIARTL", "BOSCHLTD", "BRITANNIA", "CANBK", "CHOLAFIN", "CIPLA", "COALINDIA",
    "DLF", "DABUR", "DIVISLAB", "DRREDDY", "EICHERMOT", "GAIL", "GODREJCP", "GRASIM",
    "HCLTECH", "HDFCBANK", "HDFCLIFE", "HAVELLS", "HEROMOTOCO", "HINDALCO", "HAL",
    "HINDUNILVR", "ICICIBANK", "ICICIGI", "ICICIPRULI", "ITCHOTELS", "ITC", "IOC",
    "IRCTC", "IRFC", "INDUSINDBK", "NAUKRI", "INFY", "INDIGO", "JSWENERGY",
    "JSWSTEEL", "JINDALSTEL", "JIOFIN", "KOTAKBANK", "LTIM", "LT", "LICI", "LODHA",
    "M&M", "MARUTI", "NHPC", "NTPC", "NESTLEIND", "ONGC", "PIDILITIND", "PFC",
    "POWERGRID", "PNB", "RECLTD", "RELIANCE", "SBILIFE", "MOTHERSON", "SHREECEM",
    "SHRIRAMFIN", "SIEMENS", "SBIN", "SUNPHARMA", "TVSMOTOR", "TCS", "TATACONSUM",
    "TATAMOTORS", "TATAPOWER", "TATASTEEL", "TECHM", "TITAN", "TORNTPHARM", "TRENT",
    "ULTRACEMCO", "UNIONBANK", "UNITDSPR", "VBL", "VEDL", "WIPRO", "ZOMATO", "ZYDUSLIFE"
};


    }
}
