using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Options;
using ServerVariables.Models;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Services;

namespace ServerVariables.Services;

public class ServerVariablesService(IOptionsMonitor<ServerVariablesOptions> options) : IServerVariablesService
{
    private const string IndexSection = "index";

    // Variables may be set while requests read them, so both levels are concurrent.
    // Section names are file names in a URL (vars/brand.js), so their case is ignored.
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, dynamic>> _serverVariables =
        new(StringComparer.OrdinalIgnoreCase);

    public void SetVariable(string key, dynamic value, string sectionName)
    {
        _serverVariables.GetOrAdd(sectionName, _ => new ConcurrentDictionary<string, dynamic>())[key] = (object)value;
    }

    public void SetVariable(string key, dynamic value)
    {
        SetVariable(key, (object)value, IndexSection);
    }

    public Dictionary<string, dynamic> GetSection(string section)
    {
        Dictionary<string, dynamic> result = _serverVariables.TryGetValue(section, out ConcurrentDictionary<string, dynamic>? variables)
            ? new Dictionary<string, dynamic>(variables)
            : new Dictionary<string, dynamic>();

        if (string.Equals(section, IndexSection, StringComparison.OrdinalIgnoreCase))
        {
            AddOptionValues(result);
        }

        return result;
    }

    public bool SetSection(string sectionName, Dictionary<string, dynamic> variables)
    {
        return _serverVariables.TryAdd(sectionName, new ConcurrentDictionary<string, dynamic>(variables));
    }

    public Dictionary<string, Dictionary<string, dynamic>> GetAll()
    {
        // A copy, so callers can neither change the store nor enumerate it while it changes.
        Dictionary<string, Dictionary<string, dynamic>> all = _serverVariables.ToDictionary(
            section => section.Key,
            section => new Dictionary<string, dynamic>(section.Value),
            StringComparer.OrdinalIgnoreCase);

        // The index section holds the appsettings and options values too, as index.js serves them.
        if (!all.TryGetValue(IndexSection, out Dictionary<string, dynamic>? index))
        {
            index = new Dictionary<string, dynamic>();
        }

        AddOptionValues(index);

        if (index.Count > 0)
        {
            all[IndexSection] = index;
        }

        return all;
    }

    public Attempt<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus> GetPagedItems(string orderBy, Direction orderDirection, string? filter, int skip, int take, CancellationToken cancellationToken, out int totalNumberOfItems)
    {
        totalNumberOfItems = 0;

        // A take of 0 asks for the total only.
        if (take < 0 || skip < 0 || (take > 0 && skip % take != 0))
        {
            return Attempt.FailWithStatus<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus>(CollectionOperationStatus.InvalidSkipTake, null);
        }

        Func<ServerVariablesCollectionResponseModel, string>? sortKey = orderBy.ToLowerInvariant() switch
        {
            "key" => x => x.Key,
            // Values can be strings, numbers or booleans, which don't compare with each other, so sort by their text.
            "value" => x => ValueText((object?)x.Value),
            "section" => x => x.Section,
            _ => null,
        };

        if (sortKey is null)
        {
            return Attempt.FailWithStatus<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus>(CollectionOperationStatus.InvalidOrderBy, null);
        }

        List<ServerVariablesCollectionResponseModel> items = [];
        foreach (var (section, variables) in GetAll())
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Attempt.SucceedWithStatus<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus>(CollectionOperationStatus.Success, null);
            }
            foreach (var (key, value) in variables)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return Attempt.SucceedWithStatus<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus>(CollectionOperationStatus.Success, null);
                }
                items.Add(new ServerVariablesCollectionResponseModel
                {
                    Key = key,
                    Value = value,
                    Section = section,
                });
            }
        }

        // Use filter to filter by a custom field
        if (!string.IsNullOrWhiteSpace(filter))
        {
            items = items
                .Where(x => x.Key.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                            ValueText((object?)x.Value).Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                            x.Section.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        totalNumberOfItems = items.Count;

        items = (orderDirection == Direction.Descending
                ? items.OrderByDescending(sortKey, StringComparer.OrdinalIgnoreCase)
                : items.OrderBy(sortKey, StringComparer.OrdinalIgnoreCase))
            .Skip(skip)
            .Take(take)
            .ToList();

        return Attempt.SucceedWithStatus<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus>(CollectionOperationStatus.Success, items);
    }

    private void AddOptionValues(Dictionary<string, dynamic> index)
    {
        // Variables set through the service win over the appsettings and options values.
        foreach (var (key, value) in options.CurrentValue.Values ?? [])
        {
            index.TryAdd(key, value);
        }
    }

    private static string ValueText(object? value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
}
