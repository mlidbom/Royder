using System;

namespace Royder;

/// <summary>An environment variable with a new name. The old one is read only while the new one is unset or empty.</summary>
sealed class RenamedVariable
{
   readonly string _name;
   readonly string _oldName;

   public RenamedVariable(string name, string oldName)
   {
      _name = name;
      _oldName = oldName;
   }

   /// <summary>The variable's value, or null when neither name has one.</summary>
   public string Value => ValueOf(_name) ?? ValueOf(_oldName);

   static string ValueOf(string variable) => Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value ? value : null;
}
