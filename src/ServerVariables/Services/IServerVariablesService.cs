using ServerVariables.Models;
using Umbraco.Cms.Core;

namespace ServerVariables.Services;

public interface IServerVariablesService
{
    /// <summary>
    ///     Sets a server variable
    /// </summary>
    /// <param name="key">The key</param>
    /// <param name="value">The value</param>
    /// <param name="sectionName">The section, for example a section "brand" would be imported from "vars/brand.js". Section names ignore case.</param>
    public void SetVariable(string key, dynamic value, string sectionName);

    /// <summary>
    ///     Sets a server variable
    /// </summary>
    /// <param name="key"></param>
    /// <param name="value"></param>
    public void SetVariable(string key, dynamic value);

    /// <summary>
    ///     Gets a section of server variables
    /// </summary>
    /// <param name="section">The name of the section, in any case</param>
    /// <returns>A copy of the section's variables, empty if there is no such section. The "index" section includes the appsettings and options values.</returns>
    public Dictionary<string, dynamic> GetSection(string section);

    /// <summary>
    ///     Adds a section of server variables
    /// </summary>
    /// <param name="sectionName">The name of the section</param>
    /// <param name="variables">The dictionary of the variables</param>
    /// <returns>False, and the existing section left as it is, if a section with that name exists. Use <see cref="SetVariable(string, dynamic, string)"/> to add to or overwrite one.</returns>
    public bool SetSection(string sectionName, Dictionary<string, dynamic> variables);

    /// <summary>
    ///     Gets all server variables
    /// </summary>
    /// <returns>A copy of every section, by name. The "index" section includes the appsettings and options values.</returns>
    public Dictionary<string, Dictionary<string, dynamic>> GetAll();

    /// <summary>
    ///     Gets all server variables
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <param name="orderBy">key, value or section, in any case</param>
    /// <param name="orderDirection"></param>
    /// <param name="filter">Text to find in the key, value or section</param>
    /// <param name="skip">A multiple of <paramref name="take"/></param>
    /// <param name="take">The page size; 0 returns the total only</param>
    /// <param name="totalNumberOfItems">The number of variables that match the filter</param>
    /// <returns></returns>
    public Attempt<IEnumerable<ServerVariablesCollectionResponseModel>?, CollectionOperationStatus> GetPagedItems(string orderBy, Direction orderDirection, string? filter, int skip,
        int take, CancellationToken cancellationToken, out int totalNumberOfItems);
}
