using Honu.OData;
using Honu.OData.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Honu.Starter.Api.Tests;

/// <summary>
/// The mobile app talks to the api through the DTOs of src/mobile/Honu.Starter.Mobile.Model. Both sides are generated
/// from model.blueprint.yaml; this test fails when they drift apart (a type, property, key or enum member the service
/// does not know, a type mismatch, a different base type).
/// </summary>
public sealed class MobileModelContractTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public MobileModelContractTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public void Mobile_model_fits_the_app_service()
    {
        var model = _factory.Services.GetRequiredService<HonuODataServiceRegistry>().GetByName("app").Model;

        // ObservableDto is the generated INotifyPropertyChanged base of the DTOs, not a model type: left out,
        // the DTOs count as root types like their server counterparts.
        var clientTypes = ODataContract.TypesInNamespaceOf<Mobile.Model.Machine>()
            .Where(t => t != typeof(Mobile.Model.ObservableDto));

        ODataContract.AssertCompatible(model, clientTypes, new ODataContractOptions { RequireAllModelTypes = true });
    }
}
