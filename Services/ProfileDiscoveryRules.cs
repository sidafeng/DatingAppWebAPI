using System.Linq.Expressions;
using DatingWebAPI.Models;

namespace DatingWebAPI.Services
{
    public static class ProfileDiscoveryRules
    {
        public static Expression<Func<Profile, bool>> IsEligible(DateOnly today)
        {
            DateOnly latestBirthDate = today.AddYears(-18);
            DateOnly earliestBirthDate = today.AddYears(-120);

            return profile =>
                !profile.Account.IsAdmin
                && !profile.IsDiscoveryPaused
                && profile.Location != null
                && profile.Location.SRID == 4326
                && profile.Account.DateOfBirth <= latestBirthDate
                && profile.Account.DateOfBirth >= earliestBirthDate
                && profile.Account.FirstName.Trim() != ""
                && (profile.Gender == Gender.Male
                    || profile.Gender == Gender.Female)
                && profile.PreferredMinAge.HasValue
                && profile.PreferredMinAge.Value >= 18
                && profile.PreferredMaxAge.HasValue
                && profile.PreferredMaxAge.Value >= profile.PreferredMinAge.Value
                && profile.MaxDistanceKm.HasValue
                && profile.MaxDistanceKm.Value > 0
                && profile.MaxDistanceKm.Value <= double.MaxValue
                && profile.Latitude.HasValue
                && profile.Latitude.Value >= -90
                && profile.Latitude.Value <= 90
                && profile.Longitude.HasValue
                && profile.Longitude.Value >= -180
                && profile.Longitude.Value <= 180
                && profile.GenderPreferences.Any(preference =>
                    preference.Gender == Gender.Male
                    || preference.Gender == Gender.Female)
                && profile.Photos.Any(photo =>
                    photo.IsPrimary && photo.StorageKey.Trim() != "");
        }
    }
}
