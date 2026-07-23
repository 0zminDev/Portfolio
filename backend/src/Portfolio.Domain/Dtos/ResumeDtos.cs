namespace Portfolio.Domain.Dtos;

public record ExperienceEntryDto(string Title, string Organization, string Period, IReadOnlyList<string> Bullets);

public record EducationEntryDto(string Degree, string Institution, string Status);

public record SkillGroupDto(string Name, IReadOnlyList<string> Skills);

public record ResumeDto(
    IReadOnlyList<ExperienceEntryDto> Experience,
    IReadOnlyList<EducationEntryDto> Education,
    IReadOnlyList<SkillGroupDto> Skills);
