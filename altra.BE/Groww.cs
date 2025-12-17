
using System.Text.Json;

namespace altra.BE
{
    public class GrowwPriceInfo
    {
        public decimal lastPrice { get; set; }
    }

    public class GrowwResponse
    {
        public GrowwPriceInfo priceInfo { get; set; }
    }
    public class Groww
    {
        private readonly HttpClient _httpClient;

        public Groww(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<decimal> GetLatestPricesAsync(string symbol)
        {
            try
            {
                // 1️⃣ Warm-up call to get NSE cookies (VERY IMPORTANT)
                var warmupRequest = new HttpRequestMessage(
                    HttpMethod.Get,
                    "https://www.nseindia.com/"
                );

                warmupRequest.Headers.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

                await _httpClient.SendAsync(warmupRequest);

                // 2️⃣ Actual NSE API call
                var url = $"https://www.nseindia.com/api/quote-equity?symbol={symbol}";

                var request = new HttpRequestMessage(HttpMethod.Get, url);

                request.Headers.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

                request.Headers.Add("Accept", "application/json, text/plain, */*");
                request.Headers.Add("Accept-Language", "en-US,en;q=0.9");
                request.Headers.Add("Referer", "https://www.nseindia.com/");
                request.Headers.Add("Connection", "keep-alive");

                // Browser-like fetch headers
                request.Headers.Add("Sec-Fetch-Site", "same-origin");
                request.Headers.Add("Sec-Fetch-Mode", "cors");
                request.Headers.Add("Sec-Fetch-Dest", "empty");

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"NSE HTTP {(int)response.StatusCode}");
                    return -1;
                }

                var jsonString = await response.Content.ReadAsStringAsync();

                var stockData = JsonSerializer.Deserialize<GrowwResponse>(
                    jsonString,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                return stockData?.priceInfo?.lastPrice ?? -1;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching NSE LTP: {ex.Message}");
                return -1;
            }
        }

    }

}
