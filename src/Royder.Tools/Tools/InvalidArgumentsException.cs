using System;

namespace Royder.Tools;

/// <summary>A call is refused for its arguments before its tool runs. The message, which says what the tool takes, is the answer, as an error.</summary>
sealed class InvalidArgumentsException(string message) : Exception(message);
