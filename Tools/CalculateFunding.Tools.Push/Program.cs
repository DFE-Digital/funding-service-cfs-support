using CalculateFunding.Frontend.Clients;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CalculateFunding.Frontend.Clients.SpecsClient;
using CalculateFunding.Frontend.Clients.SpecsClient.Models;
using Microsoft.Extensions.Configuration;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace CalculateFunding.Metadata.Push
{
    class Program
    {
        static void Main(string[] args)
        {
	        var config = new ConfigurationBuilder()
				.AddCommandLine(args)
				.Build();
	        var baseFolder = config["MetaDataFolder"];
	        var options = new ApiOptions
	        {
		        ApiEndpoint = config["ApiEndpoint"],
		        ApiKey = config["ApiKey"]
			};
			
			Task.Run(async () => await Sync(options, baseFolder)).Wait();

        }

	    private static async Task Sync(ApiOptions options, string baseFolder)
	    {

			var specsClient = new SpecsApiClient(options);

		    await SyncSpecifications(specsClient, Path.Combine(baseFolder, "specifications"));
	    }

	    private static async Task SyncSpecifications(SpecsApiClient specsClient, string folder)
	    {

		    var deserializer = new DeserializerBuilder()
			    .WithNamingConvention(new CamelCaseNamingConvention())
			    .Build();

		    foreach (var file in Directory.GetFiles(folder, "*.yaml"))
		    {
			    var spec = deserializer.Deserialize<Specification>(File.ReadAllText(file));

			    var existing = await specsClient.GetSpecificationByName(spec.Name);
			    if (existing.StatusCode == HttpStatusCode.NotFound)
			    {
				    var result = await specsClient.PostSpecification(new CreateSpecificationModel
				    {
					    Name = spec.Name,
					    AcademicYearId = spec.AcademicYear.Id,
					    Description = spec.Description,
					    FundingStreamId = spec.FundingStream.Id
				    });

				    existing = await specsClient.GetSpecificationByName(spec.Name);
					Console.WriteLine($"{spec.Name} created {result}");

			    }
			    else
			    {
				    Console.WriteLine($"{spec.Name} already exists");
			    }
				spec.Id = existing.Content.Id;
			    foreach (var policy in spec.Policies)
			    {
					
				    await SyncPolicy(specsClient, spec, policy);
			    }
		    }

	    }

	    private static async Task SyncPolicy(SpecsApiClient specsClient, Specification spec, Policy policy, Policy parentPolicy = null)
	    {
		    var existingPolicy = await specsClient.GetPolicyBySpecificationIdAndPolicyName(spec.Id, policy.Name);
		    if (existingPolicy.StatusCode == HttpStatusCode.NotFound)
		    {
			    var policyResult = await specsClient.PostPolicy(new CreateSubPolicyModel
				{
				    Name = policy.Name,
				    Description = policy.Description,
				    SpecificationId = spec.Id,
					ParentPolicyId = parentPolicy?.Id
			    });

			    existingPolicy = await specsClient.GetPolicyBySpecificationIdAndPolicyName(spec.Id, policy.Name);

			    if (parentPolicy == null)
			    {
				    Console.WriteLine($"{spec.Name} - Policy {policy.Name} created {policyResult.StatusCode}");
			    }
			    else
			    {
					Console.WriteLine($"{spec.Name} - Policy {policy.Name} created in {parentPolicy.Name} {policyResult.StatusCode}");
				}
			}
		    else
		    {
			    Console.WriteLine($"{spec.Name} - Policy {policy.Name} already exists");
		    }
			policy.Id = existingPolicy.Content.Id;

		    foreach (var calculation in policy.Calculations?.Where(x => x.AllocationLine?.Id != null) ?? new List<Calculation>())
		    {
			    if ((existingPolicy.Content.Calculations ?? new List<Calculation>()).All(x => x.Name != calculation.Name))
			    {
					await SyncCalculationSpec(specsClient, spec, calculation, policy);
				}

		    }

		    foreach (var subPolicy in policy.SubPolicies ?? new List<Policy>())
		    {
			    await SyncPolicy(specsClient, spec, subPolicy, policy);
		    }
	    }

	    private static async Task SyncCalculationSpec(SpecsApiClient specsClient, Specification spec, Calculation calculation,
		    Policy subPolicy)
	    {
		    var existingCalc = await specsClient.GetCalculationBySpecificationIdAndCalculationName(spec.Id, calculation.Name);
		    if (existingCalc.StatusCode == HttpStatusCode.NotFound)
		    {
			    var subPolicyResult = await specsClient.PostCalculation(new CreateCalculationModel
			    {
				    Name = calculation.Name,
				    Description = calculation.Description,
				    SpecificationId = spec.Id,
				    AllocationLineId = calculation.AllocationLine?.Id,
				    PolicyId = subPolicy.Id
			    });
			    Console.WriteLine($"{spec.Name} - Calculation {calculation.Name} created in {subPolicy.Name} {subPolicyResult.StatusCode}");
			}
		    else
		    {
			    Console.WriteLine($"{spec.Name} - Calculation {calculation.Name} already exists in {subPolicy.Name}");
		    }
	    }
    }
}