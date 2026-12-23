using AstralForge.Domain;

namespace AstralForge.Simulation;

public interface ISimulationModule
{
    string Id { get; }
    void Step(ProjectDocument project, double deltaSeconds);
}
