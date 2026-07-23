using Portfolio.Domain.Entities;

namespace Portfolio.Api.Data;

public static class DbSeeder
{
    public static void Seed(PortfolioDbContext db)
    {
        if (db.Projects.Any())
        {
            return;
        }

        db.Projects.AddRange(
            new Project
            {
                Slug = "flux-engine",
                Name = "FLUX_ENGINE",
                Category = "RUST · VULKAN · OPEN SOURCE",
                Description = "Game engine written from scratch in Rust on the Vulkan API. Renderer, ECS, asset pipeline — the foundation of Flux Creations' games.",
                RepoPath = "flux-creations/flux_engine",
                SortOrder = 1
            },
            new Project
            {
                Slug = "aroundu",
                Name = "AROUNDU",
                Category = "C# · .NET",
                Description = "Location-based social app for discovering events around you. .NET backend, built for correctness first.",
                RepoPath = "0zminDev/Aroundu",
                SortOrder = 2
            },
            new Project
            {
                Slug = "sjctl",
                Name = "SJCTL",
                Category = "GO · CLI · AI SKILLS",
                Description = "AI job-search command center for the SOLID.Jobs public API — fetches, caches and tracks offers; agent skills turn natural language into searches.",
                RepoPath = "solid-company/solid-jobs-skills",
                SortOrder = 3
            },
            new Project
            {
                Slug = "solid-jobs-client",
                Name = "SOLID-JOBS-CLIENT",
                Category = "C# · API CLIENT",
                Description = "Sample client for fetching public job offers from SOLID.Jobs — designed for external integrators and aggregators.",
                RepoPath = "solid-company/solid-jobs-client",
                SortOrder = 4
            },
            new Project
            {
                Slug = "nvim-config",
                Name = "NVIM.CONFIG",
                Category = "LUA · TOOLING",
                Description = "My own Neovim configuration, grown from kickstart.nvim.",
                RepoPath = "0zminDev/nvim.config",
                SortOrder = 5
            },
            new Project
            {
                Slug = "job-scraper",
                Name = "JOB-SCRAPER",
                Category = "GO · SCRAPING",
                Description = "Job offer aggregation experiments — scraping, normalizing and deduplicating listings.",
                RepoPath = "0zminDev/job-scraper",
                SortOrder = 6
            });

        var rustPost = new Post
        {
            Slug = "rust-game-engine",
            Title = "Why I'm writing a game engine in Rust instead of using one",
            Excerpt = "On learning things all the way down, the cost of abstractions you don't understand, and why \"just use Unity\" misses the point.",
            Tag = "GAMEDEV",
            Date = new DateOnly(2026, 6, 14),
            ReadMinutes = 9,
            LikeCount = 24,
            Content = """
                <p>Every time I mention Flux Engine, someone asks the same question: why not Unity, Godot, or Bevy? It's a fair question — and the honest answer has nothing to do with those engines being bad.</p>
                <p>I spend my days in .NET, several abstraction layers above the metal. That's the right place to build a recruitment platform. But I kept noticing I couldn't explain <em>why</em> things were fast or slow — I could only pattern-match. Writing an engine is the most brutal way I know to fix that.</p>
                <h2>The renderer is the teacher</h2>
                <p>Vulkan doesn't let you be vague. You declare every memory barrier, every image layout transition, every synchronization point. The first triangle takes a thousand lines — and every one of them teaches you something GPU drivers were silently doing for you.</p>
                <pre><code>// The moment it clicked: a swapchain is just a
                // producer-consumer queue with GPU-side locks.
                let (image_index, _) = swapchain
                    .acquire_next_image(&amp;self.image_available_semaphore)?;</code></pre>
                <p>Rust makes this tractable. The borrow checker is annoying exactly where GPU synchronization bugs live — and that's not a coincidence.</p>
                <h2>What this buys me at work</h2>
                <p>The surprising part: the engine work made me a better platform developer. Allocation patterns, cache behavior, batching — the instincts transfer directly to hot paths in .NET. Understanding things all the way down isn't a hobby separate from my job. It's the same job at a different altitude.</p>
                """
        };
        rustPost.Comments.Add(new Comment
        {
            Author = "@kdurski",
            Body = "\"The borrow checker is annoying exactly where GPU synchronization bugs live\" — this is the best one-line justification for Rust in graphics I've read.",
            CreatedAt = new DateOnly(2026, 6, 15),
            LikeCount = 12
        });
        rustPost.Comments.Add(new Comment
        {
            Author = "@0zminDev",
            Body = "Took me three deadlocked frames-in-flight to earn that sentence :) Post on semaphore timelines coming next.",
            CreatedAt = new DateOnly(2026, 6, 15),
            LikeCount = 6,
            IsAuthor = true,
            ParentCommentId = 1
        });
        rustPost.Comments.Add(new Comment
        {
            Author = "@vk_ashen",
            Body = "Curious how much of the ECS you rolled yourself vs took from hecs/bevy_ecs. Would read a whole post on the allocator story alone.",
            CreatedAt = new DateOnly(2026, 6, 17),
            LikeCount = 4
        });

        db.Posts.AddRange(
            rustPost,
            new Post
            {
                Slug = "vulkan-sync-for-csharp-devs",
                Title = "Vulkan synchronization, explained for C# devs",
                Excerpt = "Fences, semaphores and barriers mapped onto concepts you already know from async/await and the TPL.",
                Tag = "GRAPHICS",
                Date = new DateOnly(2026, 4, 2),
                ReadMinutes = 7,
                Content = "<p>Fences, semaphores and barriers mapped onto concepts you already know from async/await and the TPL.</p>"
            },
            new Post
            {
                Slug = "ef-core-query-pitfalls",
                Title = "EF Core query pitfalls we actually hit in production",
                Excerpt = "Cartesian explosions, client-side evaluation and the N+1s that made it past code review.",
                Tag = ".NET",
                Date = new DateOnly(2026, 2, 19),
                ReadMinutes = 6,
                Content = "<p>Cartesian explosions, client-side evaluation and the N+1s that made it past code review.</p>"
            },
            new Post
            {
                Slug = "monte-carlo-option-pricing-csharp",
                Title = "Pricing options with Monte Carlo in C#",
                Excerpt = "Where quant finance homework meets Span<T> — making a naive simulator 40x faster.",
                Tag = "QUANT",
                Date = new DateOnly(2025, 12, 8),
                ReadMinutes = 8,
                Content = "<p>Where quant finance homework meets Span&lt;T&gt; — making a naive simulator 40x faster.</p>"
            });

        db.ExperienceEntries.AddRange(
            new ExperienceEntry
            {
                Title = ".NET Fullstack Developer",
                Organization = "SOLID.JOBS · SOLID.COMPANY · POZNAŃ",
                Period = "2025 — NOW",
                SortOrder = 1,
                Bullets =
                [
                    "Backend services in .NET, TypeScript/Angular frontend, deployed on Azure",
                    "End-to-end feature work — database to UI — on the recruitment platform",
                    "Improving reliability of the job-matching workflow"
                ]
            },
            new ExperienceEntry
            {
                Title = "Founder & Engine Developer",
                Organization = "FLUX CREATIONS · INDIE GAME STUDIO",
                Period = "2026 — NOW",
                SortOrder = 2,
                Bullets =
                [
                    "Building Flux Engine — open-source Rust game engine on the Vulkan API",
                    "Leading engineering for the games built on top of it",
                    "Growing the project toward a proper studio"
                ]
            });

        db.EducationEntries.AddRange(
            new EducationEntry
            {
                Degree = "MSc Quantitative Finance",
                Institution = "POZNAŃ UNIVERSITY OF ECONOMICS (UEP)",
                Status = "IN PROGRESS",
                SortOrder = 1
            },
            new EducationEntry
            {
                Degree = "BEng ICT Engineering",
                Institution = "POZNAŃ UNIVERSITY OF TECHNOLOGY (PUT)",
                Status = "COMPLETED",
                SortOrder = 2
            });

        db.SkillGroups.AddRange(
            new SkillGroup { Name = "LANGUAGES", SortOrder = 1, Skills = ["C#", "TypeScript", "Rust", "Go", "SQL"] },
            new SkillGroup { Name = "BACKEND / CLOUD", SortOrder = 2, Skills = [".NET", "Azure", "PostgreSQL", "MongoDB", "Redis"] },
            new SkillGroup { Name = "FRONTEND", SortOrder = 3, Skills = ["Angular", "Tailwind", "Vite"] },
            new SkillGroup { Name = "AFTER HOURS", SortOrder = 4, Skills = ["Vulkan", "Game engines", "Neovim"] });

        db.SaveChanges();
    }
}
