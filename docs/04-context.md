# Get the variables with a context

You can consume a context to access the server variables in the backoffice. This is useful if you want to access the server variables in a custom section or dashboard.

## Usage

In any backoffice component, you can now import the server variables where you need them by accessing global context directly:

```javascript
this.consumeContext('ServerVariablesContext', async (context) => {
    const vars = await context.getSection('index');
    console.log('MyVariable', vars.MyVariable); // MyValue
});
```

This will log `MyValue` to the console. `getAll()` gives every section, by name.

The variables are loaded once, the first time you ask, and kept for the rest of the backoffice session. If loading fails, the promise rejects and the next call tries again.

This can be used in any Backoffice component that extends `UmbLitElement` or `UmbElementMixin` and therefore is a host element.

## Static access

If you want static access to the variables, you should refer to the default setup: [Usage with appsettings.json#Usage](01-appsettings.md).