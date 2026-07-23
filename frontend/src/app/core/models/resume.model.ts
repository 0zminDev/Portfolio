export interface ExperienceEntry {
  title: string;
  organization: string;
  period: string;
  bullets: string[];
}

export interface EducationEntry {
  degree: string;
  institution: string;
  status: string;
}

export interface SkillGroup {
  name: string;
  skills: string[];
}

export interface Resume {
  experience: ExperienceEntry[];
  education: EducationEntry[];
  skills: SkillGroup[];
}
