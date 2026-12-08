using PoeHelper.Application.Ports;

namespace PoeHelper.Infrastructure.Trade;

public sealed class TradeFarmSearch(string cacheDir) : IFarmTradeSearch
{
    private readonly Dictionary<FarmItemKind, FarmTrade> _trades = [];
    private TradeClient? _client;

    public async Task<FarmTradeResult> SearchAsync(string league, FarmPart part, FarmModPool pool, CancellationToken ct = default)
    {
        try
        {
            _client ??= new TradeClient(NinjaGame.Poe2, cacheDir);
            if (!_trades.TryGetValue(part.Item, out var trade))
                _trades[part.Item] = trade = new FarmTrade(pool, await _client.StatsAsync(ct));
            var query = trade.Build(part);
            var search = await _client.SearchAsync(league, query.Query, ct);
            return new FarmTradeResult(FarmTrade.SearchUrl(league, search.Id), search.Total, query.Warnings);
        }
        catch (TradeUnavailableException e)
        {
            return new FarmTradeResult(null, 0, [], e.Reason);
        }
    }
}
