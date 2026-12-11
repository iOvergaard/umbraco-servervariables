# Usage with appsettings.json

You can add variables to the importmap using the `appsettings.json` file in your project. This is useful if you want to add variables that are the same across all pages, or if you want to add variables that are not dynamic, or if the variables differ between environments.

This could be static API URLs, the current environment, or the current user.

## Configuration

Add the following to your `appsettings.json`:

```json
{
  "ServerVariables": {
    "Values": {
      "MyVariable": "MyValue"
    }
  }
}
```

Changes to the values apply without a restart.

Values from `appsettings.json` reach JavaScript as strings: `19` becomes `"19"` and `true` becomes `"true"`, as with any .NET configuration. To keep numbers and booleans, set them with the options pattern or the `IServerVariablesService` instead (see [Usage with IServerVariablesService](02-csharp.md)).

## Usage

The variables will be available in any Backoffice component under the namespace you set in the configuration:

```javascript
import vars from 'vars';

console.log(vars.MyVariable); // MyValue
```
