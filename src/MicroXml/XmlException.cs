using System;

namespace MicroXml;

/// <summary>
/// The exception that is thrown when XML is not well-formed or cannot be read for another reason.
/// </summary>
public class XmlException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="XmlException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="lineNumber">The line number of the error, starting at 1, or 0 if it is unknown.</param>
    /// <param name="linePosition">The position of the error in the line, starting at 1, or 0 if it is unknown.</param>
    public XmlException(string message, int lineNumber = 0, int linePosition = 0)
        : base(lineNumber > 0 ? message + " Line " + lineNumber.ToString() + ", position " + linePosition.ToString() + "." : message)
    {
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }

    /// <summary>Gets the line number of the error, starting at 1, or 0 if it is unknown.</summary>
    public int LineNumber { get; }

    /// <summary>Gets the position of the error in the line, starting at 1, or 0 if it is unknown.</summary>
    public int LinePosition { get; }
}
