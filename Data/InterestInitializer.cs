using DatingWebAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Data
{
    public class InterestInitializer
    {
        public static async Task InitializeAsync(
            AccountContext context,
            CancellationToken cancellationToken = default)
        {
            if (await context.Interests.AnyAsync(cancellationToken))
            {
                return;
            }

            string[] names =
            {
                "Art",
                "Astronomy",
                "Baking",
                "Basketball",
                "Board Games",
                "Book Clubs",
                "Bowling",
                "Camping",
                "Cars",
                "Chess",
                "Coffee",
                "Comedy",
                "Concerts",
                "Cooking",
                "Cycling",
                "Dancing",
                "DIY Projects",
                "Dogs",
                "Cats",
                "Fashion",
                "Fishing",
                "Fitness",
                "Food",
                "Football",
                "Gardening",
                "Golf",
                "Hiking",
                "History",
                "Horseback Riding",
                "Kayaking",
                "Karaoke",
                "Languages",
                "Live Theater",
                "Martial Arts",
                "Meditation",
                "Movies",
                "Museums",
                "Music",
                "Painting",
                "Photography",
                "Pickleball",
                "Playing Instruments",
                "Podcasts",
                "Pottery",
                "Reading",
                "Road Trips",
                "Rock Climbing",
                "Running",
                "Science",
                "Singing",
                "Skateboarding",
                "Skiing",
                "Snowboarding",
                "Soccer",
                "Stargazing",
                "Surfing",
                "Swimming",
                "Technology",
                "Tennis",
                "Travel",
                "Trivia",
                "Video Games",
                "Volleyball",
                "Volunteering",
                "Walking",
                "Water Sports",
                "Wine Tasting",
                "Woodworking",
                "Writing",
                "Yoga"
            };

            var interests = names.Select(name => new Interest
            {
                Name = name

            });

            context.Interests.AddRange(interests);

            await context.SaveChangesAsync(cancellationToken);
        }

    }
}
