using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Hub.Entities;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LearnSection.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     The learn section class
    /// </summary>
    /// <seealso cref="ASection" />
    public class LearnSection : ASection
    {
        /// <summary>
        ///     The show documentation
        /// </summary>
        private bool showDocumentation;

        /// <summary>
        ///     The show tips
        /// </summary>
        private bool showTips;

        /// <summary>
        ///     The show tutorials
        /// </summary>
        private bool showTutorials;

        /// <summary>
        ///     The show videos
        /// </summary>
        private bool showVideos;

        /// <summary>
        ///     Documentation search field buffer.
        /// </summary>
        private readonly UiTextBuffer _documentationSearchBuffer = new UiTextBuffer(100);

        /// <summary>
        ///     Initializes a new instance of the <see cref="LearnSection" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public LearnSection(SpaceWork spaceWork) : base(spaceWork)
        {
        }

        /// <summary>
        ///     Ons the init
        /// </summary>
        public override void OnInit()
        {
        }

        /// <summary>
        ///     Ons the start
        /// </summary>
        public override void OnStart()
        {
        }

        /// <summary>
        ///     Ons the update
        /// </summary>
        public override void OnUpdate()
        {
        }

        /// <summary>
        ///     Ons the render
        /// </summary>
        public override void OnRender(float scale)
        {
            ImGui.Text(Loc.T("Learn and Explore"));
            ImGui.Separator();

            if (ImGui.Button("📚 " + Loc.T("Tutorials")))
            {
                showTutorials = true;
                showDocumentation = false;
                showVideos = false;
                showTips = false;
            }

            ImGui.SameLine(); // Place the next button on the same line

            if (ImGui.Button("📖 " + Loc.T("Documentation")))
            {
                showTutorials = false;
                showDocumentation = true;
                showVideos = false;
                showTips = false;
            }

            ImGui.SameLine(); // Place the next button on the same line

            if (ImGui.Button("🎥 " + Loc.T("Videos")))
            {
                showTutorials = false;
                showDocumentation = false;
                showVideos = true;
                showTips = false;
            }

            ImGui.SameLine(); // Place the next button on the same line

            if (ImGui.Button("💡 " + Loc.T("Tips")))
            {
                showTutorials = false;
                showDocumentation = false;
                showVideos = false;
                showTips = true;
            }

            //ImGui.PopStyleColor(3);  // Reset to default button styles

            ImGui.Separator();

            if (showTutorials)
            {
                DisplayTutorials();
            }

            if (showDocumentation)
            {
                DisplayDocumentation();
            }

            if (showVideos)
            {
                DisplayVideos();
            }

            if (showTips)
            {
                DisplayTips();
            }
        }

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        public override void OnDestroy()
        {
        }


        /// <summary>
        ///     Displays the tutorials
        /// </summary>
        internal void DisplayTutorials()
        {
            ImGui.Text(Loc.T("Step-by-Step Tutorials"));
            ImGui.Separator();

            List<LearningResource> tutorials = new List<LearningResource>
            {
                new LearningResource("Getting Started", "Learn the basics of the platform", "tutorials/getting_started.html"),
                new LearningResource("Advanced Features", "Dive into advanced functionality", "tutorials/advanced_features.html"),
                new LearningResource("Customization", "Tailor the platform to your needs", "tutorials/customization.html")
            };

            foreach (LearningResource tutorial in tutorials)
            {
                ImGui.BulletText(Loc.F("{0}: {1}", Loc.T(tutorial.Title), Loc.T(tutorial.Description)));
                if (ImGui.Button(Loc.T("Open") + $"##{tutorial.Title}"))
                {
                    PlatformLauncher.OpenUrl(tutorial.Url);
                }
            }
        }

        /// <summary>
        ///     Displays the documentation
        /// </summary>
        private void DisplayDocumentation()
        {
            ImGui.Text(Loc.T("Search Documentation"));
            _documentationSearchBuffer.InputText(Loc.T("Search") + "##LearnSearch", 100);
            string searchQuery = _documentationSearchBuffer.Text;

            ImGui.NewLine();
            ImGui.Text(Loc.T("Popular Topics:"));
            ImGui.BulletText(Loc.T("API Reference"));
            ImGui.BulletText(Loc.T("Configuration Guide"));
            ImGui.BulletText(Loc.T("Deployment Guide"));

            if (!string.IsNullOrEmpty(searchQuery))
            {
                ImGui.NewLine();
                ImGui.Text(Loc.F("Search results for: {0}", searchQuery));
                ImGui.BulletText(Loc.T("Result 1"));
                ImGui.BulletText(Loc.T("Result 2"));
                ImGui.BulletText(Loc.T("Result 3"));
            }
        }


        /// <summary>
        ///     Displays the videos
        /// </summary>
        internal void DisplayVideos()
        {
            ImGui.Text(Loc.T("Learning Videos"));
            ImGui.Separator();

            List<LearningResource> videos = new List<LearningResource>
            {
                new LearningResource("Introduction Video", "A quick introduction to the platform", "videos/introduction.mp4"),
                new LearningResource("Feature Overview", "Detailed explanation of features", "videos/features.mp4"),
                new LearningResource("Webinar Replay", "Watch a recent webinar", "videos/webinar.mp4")
            };

            foreach (LearningResource video in videos)
            {
                if (ImGui.Button($"▶ {Loc.T(video.Title)}"))
                {
                    PlatformLauncher.OpenUrl(video.Url);
                }
            }
        }

        /// <summary>
        ///     Displays the tips
        /// </summary>
        private static void DisplayTips()
        {
            List<string> tips = new List<string>
            {
                "Use keyboard shortcuts to speed up your workflow.",
                "Regularly check for updates to stay up-to-date.",
                "Explore community forums for additional support.",
                "Customize your settings for better performance."
            };

            ImGui.Text(Loc.T("Quick Tips"));
            ImGui.Separator();

            for (int i = 0; i < tips.Count; i++)
            {
                ImGui.BulletText(Loc.T(tips[i]));
            }
        }
    }
}