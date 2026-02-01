// Server Implementation for DataProvider gRPC

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Deltaattrib.Dataprovider;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace DataProvider.Services
{
    public sealed class GetPortfolioDataService : GetPortfolioData.GetPortfolioDataBase
    {
        public override async Task GetAssetRows(
            AssetRowsQuery request,
            IServerStreamWriter<Row> responseStream,
            ServerCallContext context
        )
        {
            //Create the dummy market data
            //

            //Possible asset universe
            var assetSectorPairs = new List<(string Asset, string Sector)>
            {
                ("Tesla", "Tech"),
                ("Apple", "Tech"),
                ("BP", "Energy"),
                ("EDF", "Energy"),
                ("JPM", "Financials"),
                ("UBS", "Financials"),
            };

            double totWeight = 0;
            var portWeights = new List<double> { };
            var selectedPairs = new List<(string Asset, string Sector)> { };
            while (totWeight < 1)
            {
                //Select an asset randomly from the list using linq
                // Very inefficent O(n log(n)) - just to use linq
                var rng = Random.Shared;
                var pick = assetSectorPairs
                    .OrderBy(_ => rng.Next()) // Assign each pair a random id and order them
                    .First(); //Select the first

                double randWeight = 0.05 + (0.15) * Random.Shared.NextDouble();
                totWeight += randWeight;
                portWeights.Add(randWeight);

                selectedPairs.Add(pick);
            }

            double lastAdded = portWeights[portWeights.Count - 1];
            totWeight -= lastAdded;
            portWeights[portWeights.Count - 1] = 1 - totWeight;

            //Itterate through days from start to finish

            double benchWeight = 1 / portWeights.Count;
            int pos = 0;
            for (
                var date = request.StartDate.ToDateTime();
                date <= request.EndDate.ToDateTime();
                date.AddDays(1)
            )
            {
                var row = new Row
                {
                    DateStamp = Timestamp.FromDateTime(date),
                    PortWeight = portWeights[pos],
                    BenchWeight = benchWeight,
                    AssetRet = -0.2 + 0.4 * Random.Shared.NextDouble(),
                    SectorID = selectedPairs[pos].Sector,
                    AssetID = selectedPairs[pos].Asset,
                };
                await responseStream.WriteAsync(row);
                await Task.Delay(50, context.CancellationToken);
                pos++;
            }
        }
    }
}
