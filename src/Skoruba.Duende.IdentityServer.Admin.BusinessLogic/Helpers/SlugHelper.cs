// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Helpers
{
    /// <summary>
    /// Turns display names into the URL segments used by /o/{org}/p/{project}.
    /// </summary>
    public static class SlugHelper
    {
        private static readonly Regex NonSlugCharacters = new("[^a-z0-9]+", RegexOptions.Compiled);

        private static readonly Regex RepeatedHyphens = new("-{2,}", RegexOptions.Compiled);

        /// <summary>
        /// Produces a lowercase, hyphen-separated slug. Accented characters are
        /// reduced to their base letter so that "Björn AB" yields "bjorn-ab" rather
        /// than losing the letter entirely.
        /// </summary>
        /// <returns>
        /// The slug, or an empty string when <paramref name="value"/> contains
        /// nothing slug-able (for example a name written entirely in a script with
        /// no Latin transliteration). Callers must handle that case rather than
        /// storing an empty slug.
        /// </returns>
        public static string Slugify(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);

            var builder = new StringBuilder(normalized.Length);

            foreach (var character in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(character);
                }
            }

            var slug = builder.ToString().Normalize(NormalizationForm.FormC);

            slug = NonSlugCharacters.Replace(slug, "-");
            slug = RepeatedHyphens.Replace(slug, "-").Trim('-');

            if (slug.Length > maxLength)
            {
                slug = slug[..maxLength].Trim('-');
            }

            return slug;
        }

        /// <summary>
        /// Appends a short random suffix so a colliding slug can be retried without
        /// asking the user to rename anything.
        /// </summary>
        public static string WithRandomSuffix(string slug, int maxLength)
        {
            var suffix = "-" + Guid.NewGuid().ToString("N")[..6];

            if (slug.Length + suffix.Length > maxLength)
            {
                slug = slug[..(maxLength - suffix.Length)].Trim('-');
            }

            return slug + suffix;
        }
    }
}
