namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Validates that a file system operation is safe to execute.
/// </summary>
public interface ISecurityValidator
{
    (bool IsSafe, string Reason) ValidatePath(string path);
    (bool IsSafe, string Reason) ValidateDeleteOperation(string path);
    (bool IsSafe, string Reason) ValidateMoveOperation(string sourcePath, string destinationPath);
    bool IsDestructiveAction(string actionType);
}
