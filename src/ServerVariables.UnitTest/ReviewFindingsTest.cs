using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ServerVariables.Controllers;
using ServerVariables.Models;
using ServerVariables.Services;
using Umbraco.Cms.Core;

namespace ServerVariables.UnitTest;

public class ReviewFindingsTest
{
    private TestOptionsMonitor<ServerVariablesOptions> _options;
    private ServerVariablesService _service;

    [SetUp]
    public void Setup()
    {
        _options = new TestOptionsMonitor<ServerVariablesOptions>(new ServerVariablesOptions
        {
            Values = new Dictionary<string, dynamic> { { "FromOptions", "options" } },
        });
        _service = new ServerVariablesService(_options);
    }

    private (List<ServerVariablesCollectionResponseModel>? Items, int Total, CollectionOperationStatus Status) Page(
        string orderBy = "key", Direction direction = Direction.Ascending, string? filter = null, int skip = 0, int take = 100)
    {
        var result = _service.GetPagedItems(orderBy, direction, filter, skip, take, CancellationToken.None, out var total);
        return (result.Result?.ToList(), total, result.Status);
    }

    [Test]
    public void ConcurrentWritesAndReads_LoseNothingAndDoNotThrow()
    {
        var errors = new ConcurrentQueue<Exception>();

        Parallel.For(0, 100_000, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
        {
            try
            {
                if (i % 2 == 0)
                {
                    _service.SetVariable($"k{i}", i, $"s{i % 50}");
                }
                else
                {
                    _service.GetSection($"s{i % 50}");
                    if (i % 1000 == 1)
                    {
                        _service.GetAll();
                    }
                }
            }
            catch (Exception e)
            {
                errors.Enqueue(e);
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(_service.GetAll().Where(s => s.Key != "index").Sum(s => s.Value.Count), Is.EqualTo(50_000));
        });
    }

    [Test]
    public void GetAll_ReturnsACopy()
    {
        _service.SetVariable("key", "value", "brand");

        _service.GetAll()["brand"]["key"] = "changed";
        _service.GetSection("brand")["key"] = "changed";

        Assert.That(_service.GetSection("brand")["key"], Is.EqualTo("value"));
    }

    [Test]
    public void GetAll_IncludesTheOptionValuesInIndex_AndServiceValuesWin()
    {
        _options.CurrentValue.Values!["Shared"] = "from options";
        _service.SetVariable("Shared", "from service");

        Dictionary<string, Dictionary<string, dynamic>> all = _service.GetAll();

        Assert.Multiple(() =>
        {
            Assert.That(all["index"]["FromOptions"], Is.EqualTo("options"));
            Assert.That(all["index"]["Shared"], Is.EqualTo("from service"));
        });
    }

    [Test]
    public void GetAll_HasAnIndexSection_WhenOnlyOptionsSetValues()
    {
        Assert.That(_service.GetAll()["index"]["FromOptions"], Is.EqualTo("options"));
    }

    [Test]
    public void GetPagedItems_ListsTheOptionValues()
    {
        var (items, total, _) = Page();

        Assert.Multiple(() =>
        {
            Assert.That(total, Is.EqualTo(1));
            Assert.That(items!.Single().Key, Is.EqualTo("FromOptions"));
            Assert.That(items!.Single().Section, Is.EqualTo("index"));
        });
    }

    [Test]
    public void GetPagedItems_CountsTheTotalAfterTheFilter()
    {
        _service.SetVariable("apiKey", "1");
        _service.SetVariable("apiUrl", "u");
        _service.SetVariable("brand", "b", "brand");

        var (items, total, _) = Page(filter: "api", take: 1);

        Assert.Multiple(() =>
        {
            Assert.That(total, Is.EqualTo(2));
            Assert.That(items, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void GetPagedItems_WithTakeZero_ReturnsTheTotalOnly()
    {
        _service.SetVariable("apiKey", "1");

        var (items, total, status) = Page(take: 0);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(CollectionOperationStatus.Success));
            Assert.That(total, Is.EqualTo(2));
            Assert.That(items, Is.Empty);
        });
    }

    [Test]
    public void GetPagedItems_OrdersByValue_WithMixedTypes()
    {
        _service.SetVariable("text", "b");
        _service.SetVariable("flag", true);
        _service.SetVariable("count", 3);
        _service.SetVariable("nothing", null!);

        var (items, _, status) = Page(orderBy: "value");

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(CollectionOperationStatus.Success));
            Assert.That(items!.Select(i => i.Key), Is.EqualTo(new[] { "nothing", "count", "text", "FromOptions", "flag" }));
        });
    }

    [Test]
    public void GetPagedItems_FiltersNullValues()
    {
        _service.SetVariable("nothing", null!);

        Assert.That(Page(filter: "noth").Total, Is.EqualTo(1));
    }

    [Test]
    public void GetPagedItems_IgnoresTheCaseOfOrderBy()
    {
        _service.SetVariable("a", "1");

        var (items, _, status) = Page(orderBy: "Key", direction: Direction.Descending);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(CollectionOperationStatus.Success));
            Assert.That(items!.First().Key, Is.EqualTo("FromOptions"));
        });
    }

    [Test]
    public void GetPagedItems_RejectsAnUnknownOrderBy()
    {
        var (_, _, status) = Page(orderBy: "colour");

        Assert.That(status, Is.EqualTo(CollectionOperationStatus.InvalidOrderBy));
    }

    [Test]
    public void SectionNames_IgnoreCase()
    {
        _service.SetVariable("brand", "My Brand", "brand");
        _service.SetVariable("colour", "green", "Brand");

        Dictionary<string, dynamic> section = _service.GetSection("BRAND");

        Assert.Multiple(() =>
        {
            Assert.That(section["brand"], Is.EqualTo("My Brand"));
            Assert.That(section["colour"], Is.EqualTo("green"));
            Assert.That(_service.GetAll().Keys.Count(k => k.Equals("brand", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1));
        });
    }

    [Test]
    public void SetSection_LeavesAnExistingSectionAsItIs()
    {
        _service.SetSection("brand", new Dictionary<string, dynamic> { { "brand", "first" } });

        var added = _service.SetSection("Brand", new Dictionary<string, dynamic> { { "brand", "second" } });

        Assert.Multiple(() =>
        {
            Assert.That(added, Is.False);
            Assert.That(_service.GetSection("brand")["brand"], Is.EqualTo("first"));
        });
    }

    [Test]
    public void OptionValues_AreReadLive()
    {
        _options.CurrentValue = new ServerVariablesOptions { Values = new Dictionary<string, dynamic> { { "FromOptions", "reloaded" } } };

        Assert.Multiple(() =>
        {
            Assert.That(_service.GetSection("index")["FromOptions"], Is.EqualTo("reloaded"));
            Assert.That(_service.GetAll()["index"]["FromOptions"], Is.EqualTo("reloaded"));
        });
    }

    [Test]
    public void Module_IsServedAsADefaultExportOfJson()
    {
        _service.SetVariable("apiUrl", "https://api.example.com");
        _service.SetVariable("isEnabled", true);
        _service.SetVariable("count", 3);
        var controller = new ServerVariablesController(_service, _options)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

        var result = (ContentResult)controller.Index("index");

        var json = result.Content!["export default ".Length..^1];
        var values = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(json)!;

        Assert.Multiple(() =>
        {
            Assert.That(result.Content, Does.StartWith("export default {").And.EndWith("};"));
            Assert.That(values["apiUrl"].GetString(), Is.EqualTo("https://api.example.com"));
            Assert.That(values["isEnabled"].GetBoolean(), Is.True);
            Assert.That(values["count"].GetInt32(), Is.EqualTo(3));
            Assert.That(values["FromOptions"].GetString(), Is.EqualTo("options"));
            Assert.That(controller.Response.Headers.ContentType.ToString(), Is.EqualTo("application/javascript"));
        });
    }
}
