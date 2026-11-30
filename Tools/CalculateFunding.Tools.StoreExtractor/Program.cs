using CalculateFunding.Models.Specs;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Sql;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.Converters;
using YamlDotNet.Serialization.NamingConventions;

namespace StoreExporter
{
    public static class Extensions
    {
        public static T Get<T>(this SqlDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
                return default(T);
            return reader.GetFieldValue<T>(index);
        }
    }
    class Program
    {
        private const string BaseFolder = @"..\..\..\..\Metadata";
        static void Main(string[] args)
        {
            ExtractPeriods();
            ExtractFundingStreams("funding-streams");
            ExtractDatasetDefinitions();
            //ExtractProducts("1718_%", "Academies");
            //ExtractProducts("%YP 2017%", "YP");
        }

        private static void ExtractDatasetDefinitions()
        {
            var connection = GetOpenConnection();

            var command = new SqlCommand(@"

                select top 1000 DS_ID, Parent_ID, Hierarchy_Item_Type_ID, Name, Description from DS_Hierarchy_Items hi

            ", connection);
            var records = new List<HierarchyItemRecord>();
            var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var i = 0;
                records.Add(new HierarchyItemRecord
                {
                    ID = reader.Get<int>(i++),
                    ParentID = reader.Get<int>(i++),
                    Type = reader.Get<int>(i++),
                    Name = reader.Get<string>(i++),
                    Description = reader.Get<string>(i++)
                });
            }

            var byParent = records.GroupBy(x => x.ParentID).ToDictionary(x => x.Key);

            var datasets = records.Where(x => x.Type == 2);

            Serializer serializer = Yaml();

            var datasetFolder = Path.Combine(BaseFolder, "dataset-definitions");

            Directory.CreateDirectory(datasetFolder);
            foreach (var dataset in datasets)
            {
                var datasetDefinition = new DatasetDefinition
                {
                    Id = dataset.ID.ToString(),
                    Name = dataset.Name,
                    Description = dataset.Description,
                    TableDefinitions = new List<TableDefinition>()
                };
                if (byParent.TryGetValue(dataset.ID, out var tables))
                {
                    foreach (var table in tables)
                    {
                        if(byParent.TryGetValue(dataset.ID, out var fields))
                        {
                            datasetDefinition.TableDefinitions.Add(new TableDefinition
                            {
                                Id = table.ID.ToString(),
                                Name = table.Name,
                                Description = table.Description,
                                FieldDefinitions = fields.Select(x => new FieldDefinition
                                {
                                    Id = x.ID.ToString(),
                                    Name = x.Name,
                                    Description = x.Description,
                                }).ToList()
                            });
                        }

                    }
                }

                var yaml = serializer.Serialize(datasetDefinition);
                File.WriteAllText(Path.Combine(datasetFolder, $"{dataset.Name.ToLowerInvariant().Replace("/", "-").Replace(" ", "")}.yaml"), yaml);
            }




        }

        private static void ExtractPeriods()
        {
            var connection = GetOpenConnection();

            var command = new SqlCommand(@"

select Data, Value, IsDefault, OrderId From DS_LookUp where LookUpGroup = 'Periods'

            ", connection);
            var records = new List<LookupRecord>();
            var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var i = 0;
                records.Add(new LookupRecord
                {
                    Id = reader.Get<string>(i++),
                    Name = reader.Get<string>(i++),
                    IsDefault = reader.Get<bool>(i++),
                    Order = reader.Get<int>(i++),
                });
            }

            var periods = records.OrderBy(x => x.Order).Select(x => new Period
            {
                Id = x.Id,
                Name = x.Name,
                PeriodType = PeriodType.AcademicYear,
                StartDate = DateTimeOffset.Parse($"{x.Id.Substring(0, 4)}/9/1"),
                EndDate = DateTimeOffset.Parse($"{x.Id.Substring(0, 4)}/9/1").AddYears(1).AddDays(-1),
            });

            Serializer serializer = Yaml();



            var yaml = serializer.Serialize(periods);
            File.WriteAllText(Path.Combine(BaseFolder, $"periods.yaml"), yaml);

        }

        private static void ExtractFundingStreams(string folder)
        {
            var connection = GetOpenConnection();

            var command = new SqlCommand(@"

select Budget_ID as FundingStream, DS_LookUp.Data as FundingStreamName , Allocation_Lines.Allocation_ID, Allocation_Description as AllocationName FROM  Allocation_Lines 
left outer join DS_LookUp ON Allocation_Lines.Budget_Id = DS_LookUp.Value 

 AND LookUpGroup = 'Budgets' 

            ", connection);
            var allocationLines = new List<AllocationLineRecord>();
            var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var i = 0;
                allocationLines.Add(new AllocationLineRecord
                {
                    FundingStreamId = reader.Get<string>(i++),
                    FundingStreamName = reader.Get<string>(i++),
                    Id = reader.Get<string>(i++),
                    Name = reader.Get<string>(i++),
                });
            }

            var fundingStreams = new Dictionary<string, FundingStream>();

            foreach (var line in allocationLines)
            {
                FundingStream fundingStream;
                if (!fundingStreams.TryGetValue(line.FundingStreamId, out fundingStream))
                {
                    fundingStream = new FundingStream
                    {
                        Id = line.FundingStreamId,
                        Name = line.Name,
                        AllocationLines = new List<AllocationLine>()
                    };
                    fundingStreams.Add(line.FundingStreamId, fundingStream);
                }
                fundingStream.AllocationLines.Add(new AllocationLine
                {
                    Id = line.Id,
                    Name = line.Name
                });
            }

            Serializer serializer = Yaml();

            Directory.CreateDirectory(Path.Combine(BaseFolder, folder));

            foreach (var fs in fundingStreams.Values)
            {
                var yaml = serializer.Serialize(fs);
                File.WriteAllText(Path.Combine(BaseFolder, $"{folder}\\{fs.Id.ToLowerInvariant()}.yaml"), yaml);
            }



        }

        private static Serializer Yaml()
        {
            var builder =
                new SerializerBuilder()
                    .WithNamingConvention(new CamelCaseNamingConvention())
                    .WithTypeConverter(new DateTimeOffsetConverter());

            var serializer = builder.Build();
            return serializer;
        }

        private static SqlConnection GetOpenConnection()
        {
            var builder = new SqlConnectionStringBuilder()
            {
                DataSource = "t1prsqlAOL001.ad.hq.dept",
                InitialCatalog = "TheStore",
                IntegratedSecurity = true
            };
            var connection = new SqlConnection(builder.ToString());
            connection.Open();
            return connection;
        }

        private static void ExtractProducts(string like, string folder)
        {
            var products = new Dictionary<Tuple<int, int>, ProductRecord>();
            var allocationLines = new List<AllocationLineRecord>();
            var connection = GetOpenConnection();

            var command = new SqlCommand(@"
select P.id, P.Name, P.Script, F.Name, pt.Description as ProductType, s.Id as ScenarioId, s.Name as ScenarioName, p.decimalPlaces , DS_LookUp.Value as PeriodId, DS_LookUp.Data as PeriodName
from Mdl_Products P
left outer join Mdl_ScenarioFolders F on P.FolderId = F.Id
inner join Mdl_ProductTypes PT on p.ProductTypeId = PT.Id
inner join Mdl_Scenarios S on s.Id = p.ScenarioId
inner join DS_LookUp ON s.PeriodId = DS_LookUp.Value 
 AND LookUpGroup = 'Periods' 

", connection);
            command.Parameters.AddWithValue("@Like", like);
            var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var id = reader.GetInt32(0);
                var scenarioId = reader.GetInt32(5);
                products.Add(new Tuple<int, int>(scenarioId, id), new ProductRecord
                {
                    Name = reader.IsDBNull(1) ? null : reader.GetString(1),
                    Script = reader.IsDBNull(2) ? null : reader.GetString(2),
                    FolderName = reader.IsDBNull(3) ? null : reader.GetString(3),
                    ProductType = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ScenarioId = scenarioId,
                    ScenarioName = reader.IsDBNull(6) ? null : reader.GetString(6),
                    DecimalPlaces = reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                    PeriodId = reader.IsDBNull(8) ? null : reader.GetString(8),
                    PeriodName = reader.IsDBNull(9) ? null : reader.GetString(9),
                    Id = id,
                });
            }

            command = new SqlCommand(@"



select Mdl_ScenarioAllocationLines.ScenarioId, Budget_ID as FundingStream, DS_LookUp.Data as FundingStreamName , Allocation_Lines.Allocation_ID, Allocation_Description as AllocationName, LinkedProducts FROM Mdl_Scenarios S 
inner join Mdl_ScenarioAllocationLines On  s.Id = Mdl_ScenarioAllocationLines.ScenarioId
inner join Allocation_Lines ON Mdl_ScenarioAllocationLines.AllocationId = Allocation_Lines.Allocation_ID
inner join DS_LookUp ON Allocation_Lines.Budget_Id = DS_LookUp.Value 

 AND LookUpGroup = 'Budgets' 

            ", connection);
            command.Parameters.AddWithValue("@Like", like);
            reader.Close();
            reader = command.ExecuteReader();
            while (reader.Read())
            {
                allocationLines.Add(new AllocationLineRecord
                {
                    ScenarioId = reader.GetInt32(0),
                    FundingStreamId = reader.IsDBNull(1) ? null : reader.GetString(1),
                    FundingStreamName = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Id = reader.GetString(3),
                    Name = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ProductIds = reader.IsDBNull(5) ? null : reader.GetString(5),
                });
            }

            foreach (var line in allocationLines)
            {
                var split = line.ProductIds?.Split(',');
                if (split != null)
                {
                    foreach (var id in split)
                    {
                        if(int.TryParse(id.Trim(), out var idInt))
                        {
                            if (products.TryGetValue(new Tuple<int, int>(line.ScenarioId, idInt), out var product))
                            {
                                product.AllocationLineId = line.Id;
                                product.AllocationLineName = line.Name;
                                product.FundingStreamId = line.FundingStreamId;
                                product.FundingStreamName = line.FundingStreamName;
                            }
                        }

                    }
                }

            }


            Directory.CreateDirectory(folder);

            File.WriteAllText($"{folder}\\allocationlines.csv", $"\"Id\",\"Name\",\"FundingStreamId\"{Environment.NewLine}");
            File.AppendAllLines($"{folder}\\allocationLines.csv", allocationLines.Select(x => $"\"{x.Id}\",\"{x.Name}\",\"{x.FundingStreamId}\",\"{x.FundingStreamName}\""));

            File.WriteAllText($"{folder}\\products.csv", $"Id,Name,Scenario,Folder,AllocationLineId,AllocationLineName,ProductType,DecimalPlaces{ Environment.NewLine}");
            File.AppendAllLines($"{folder}\\products.csv", products.Values.Select(x => $"\"{x.Id}\",\"{x.Name}\",\"{x.ScenarioName}\",\"{x.FolderName}\",\"{x.AllocationLineId}\",\"{x.AllocationLineName}\",\"{x.ProductType}\",\"{x.DecimalPlaces}\""));

            File.WriteAllText($"{folder}\\products.json", JsonConvert.SerializeObject(products.Values.Where(x => x.AllocationLineId != null)));
        }
    }


}
