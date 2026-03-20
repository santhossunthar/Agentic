using Agent.Core.Models;

namespace Agent.Core.Services;

public interface ISocSecurityPolicyService
{
    SocPolicyDecision Evaluate(string text);
}
