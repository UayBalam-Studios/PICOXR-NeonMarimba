using System;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>
    /// Marks a serialized reference that may stay empty by design (a button style without a glow, say). SceneWiringTests
    /// requires every other project reference in the setup-built scenes to be wired.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class OptionalReferenceAttribute : Attribute
    {
    }
}
