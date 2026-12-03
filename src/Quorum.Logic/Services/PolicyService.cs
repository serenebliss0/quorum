
using Quorum.Data.Models;
using Quorum.Data.Storage;

namespace Quorum.Logic.Services;

public class PolicyService
{
    private readonly IDataStore _store;

    public PolicyService(IDataStore store)
    {
        _store = store;
    }

    public AcademicPolicy GetPolicy()
    {
        AcademicPolicy policy = _store.LoadPolicy();
        AcademicPolicy defaults = new();

        if (policy.Departments is null || policy.Departments.Count == 0)
            policy.Departments = [.. defaults.Departments];

        if (policy.Levels is null || policy.Levels.Count == 0)
            policy.Levels = [.. defaults.Levels];

        return policy;
    }

    public OperationResult SavePolicy(
        User actor,
        AcademicPolicy policy)
    {

        //handle a bunch of error cases
        if (actor is null ||
            actor.Role != UserRole.Administrator)
        {
            return OperationResult.Failure(
                "Only administrators can update academic policy."
            );
        }

        if (policy is null)
        {
            return OperationResult.Failure(
                "Academic policy cannot be empty."
            );
        }

        if (policy.MinCredits < 0)
        {
            return OperationResult.Failure(
                "Minimum credits cannot be negative."
            );
        }

        if (policy.MaxCredits < policy.MinCredits)
        {
            return OperationResult.Failure(
                "Maximum credits cannot be less than minimum credits."
            );
        }

        if (policy.RegistrationEnd <= policy.RegistrationStart)
        {
            return OperationResult.Failure(
                "Registration end must be after registration start."
            );
        }

        string normalizedDomain = NormalizeEmailDomain(policy.AllowedEmailDomain);
        if (!string.IsNullOrEmpty(normalizedDomain) &&
            (normalizedDomain.Contains('@') || normalizedDomain.Contains(' ') || !normalizedDomain.Contains('.')))
        {
            return OperationResult.Failure(
                "Allowed email domain must look like pau.edu.ng."
            );
        }

        policy.AllowedEmailDomain = normalizedDomain;
        policy.Departments = NormalizeOptionList(policy.Departments);
        policy.Levels = NormalizeOptionList(policy.Levels);

        if (policy.Departments.Count == 0)
        {
            return OperationResult.Failure(
                "Configure at least one allowed department."
            );
        }

        if (policy.Levels.Count == 0)
        {
            return OperationResult.Failure(
                "Configure at least one allowed academic level."
            );
        }

        _store.SavePolicy(policy);

        return OperationResult.Success(
            "Academic policy saved successfully."
        );
    }


    public bool IsRegistrationOpen(DateTime now)
    {
        AcademicPolicy policy = _store.LoadPolicy();

        return now.Date >= policy.RegistrationStart.Date &&
            now.Date <= policy.RegistrationEnd.Date;
    }

    public static string NormalizeEmailDomain(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return string.Empty;

        return domain.Trim().TrimStart('@').ToLowerInvariant();
    }

    public static List<string> NormalizeOptionList(IEnumerable<string>? values)
    {
        if (values is null) return [];

        List<string> result = [];
        foreach (string value in values)
        {
            string trimmed = value.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) &&
                !result.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(trimmed);
            }
        }
        return result;
    }
}

