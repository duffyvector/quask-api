    /// <summary>
    /// Expands vague or generic queries to more specific search terms.
    /// Handles possession pronouns (your, my, our) by converting to business context.
    /// </summary>
    private string ExpandQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return query;

        var queryLower = query.ToLower().Trim();

        // Multi-word phrase replacements FIRST (longest phrases first to avoid partial replacements)
        // Critical for common queries like "what are your store hours?"
        var phrases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Hours-related queries (handle early before "your store" substitution)
            { "your store hours", "store hours location times" },
            { "your hours", "store hours location times" },
            { "store hours", "store hours location times" },
            { "business hours", "store hours location times" },
            { "operating hours", "store hours location times" },
            { "what are your hours", "store hours location times" },
            { "when are you open", "store hours location times" },
            
            // Showroom/Location/Store combinations
            { "your showroom", "showroom locations store" },
            { "your location", "store locations branches" },
            { "your store", "store locations branches" },
            { "your stores", "store locations branches" },
            { "your service", "service locations coverage area" },
            { "your area", "service area coverage region" },
            { "your office", "office locations branches" },
            { "your warehouse", "warehouse locations distribution" },
            { "your facility", "facility locations branches" },
            { "your facilities", "facility locations branches" },
            { "our showroom", "showroom locations store" },
            { "our location", "store locations branches" },
            { "our store", "store locations branches" },
            { "our service", "service locations coverage area" },
            { "my location", "store locations branches" },
            { "my nearest location", "nearest store location" },
            { "where are you", "location store address contact" },
            { "where are we", "location store address contact" },
            { "where is", "location address contact store" }
        };

        foreach (var kvp in phrases)
        {
            queryLower = queryLower.Replace(kvp.Key, kvp.Value);
        }

        return queryLower switch
        {
            "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
            "window types" => "vinyl windows wood windows fiberglass windows replacement",
            "window materials" => "vinyl wood fiberglass composite windows",
            
            "doors" or "door" => "replacement doors entry sliding patio french",
            "door types" => "entry doors patio doors sliding doors",
            
            "warranty" or "guarantee" => "warranty coverage protection guarantee structural",
            "warranty length" => "warranty years coverage duration protection",
            "warranty info" => "limited lifetime warranty structural warranty protection",
            
            "price" or "pricing" or "cost" => "pricing price cost value investment estimate",
            "how much" => "price cost pricing estimate investment",
            "affordable" or "cheap" => "price cost value affordable budget",
            
            "installation" or "install" => "installation install professional service setup",
            "how to install" => "installation process professional installer",
            "service" => "installation service professional warranty locations",
            
            "products" => "windows doors replacement products options",
            "what do you offer" => "products services windows doors replacement",
            
            "features" => "features benefits options specifications performance",
            "benefits" => "benefits features advantages energy efficient",
            "quality" => "quality durable durability materials craftsmanship",
            
            "energy" or "energy efficient" => "energy efficient insulation thermal performance weatherproofing",
            "efficient" => "efficiency energy performance insulation",
            
            // Location-related queries
            "showroom" or "showrooms" => "showroom locations store branches",
            "location" or "locations" => "store locations branches office addresses",
            "store" or "stores" => "store locations branches showroom contact",
            "office" or "offices" => "office location address contact",
            "where" => "location store address contact branches",
            "nearby" or "near me" => "nearby locations closest store contact",
            "contact" => "contact information phone address location",
            "hours" or "open" => "hours of operation location address",
            "address" or "addresses" => "address location contact store",
            
            _ => queryLower
        };
    }    /// <summary>
    /// Expands vague or generic queries to more specific search terms.
    /// Handles possession pronouns (your, my, our) by converting to business context.
    /// </summary>
    private string ExpandQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return query;

        var queryLower = query.ToLower().Trim();

        // Multi-word phrase replacements FIRST (longest phrases first to avoid partial replacements)
        // Critical for common queries like "what are your store hours?"
        var phrases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Hours-related queries (handle early before "your store" substitution)
            { "your store hours", "store hours location times" },
            { "your hours", "store hours location times" },
            { "store hours", "store hours location times" },
            { "business hours", "store hours location times" },
            { "operating hours", "store hours location times" },
            { "what are your hours", "store hours location times" },
            { "when are you open", "store hours location times" },
            
            // Showroom/Location/Store combinations
            { "your showroom", "showroom locations store" },
            { "your location", "store locations branches" },
            { "your store", "store locations branches" },
            { "your stores", "store locations branches" },
            { "your service", "service locations coverage area" },
            { "your area", "service area coverage region" },
            { "your office", "office locations branches" },
            { "your warehouse", "warehouse locations distribution" },
            { "your facility", "facility locations branches" },
            { "your facilities", "facility locations branches" },
            { "our showroom", "showroom locations store" },
            { "our location", "store locations branches" },
            { "our store", "store locations branches" },
            { "our service", "service locations coverage area" },
            { "my location", "store locations branches" },
            { "my nearest location", "nearest store location" },
            { "where are you", "location store address contact" },
            { "where are we", "location store address contact" },
            { "where is", "location address contact store" }
        };

        foreach (var kvp in phrases)
        {
            queryLower = queryLower.Replace(kvp.Key, kvp.Value);
        }

        return queryLower switch
        {
            "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
            "window types" => "vinyl windows wood windows fiberglass windows replacement",
            "window materials" => "vinyl wood fiberglass composite windows",
            
            "doors" or "door" => "replacement doors entry sliding patio french",
            "door types" => "entry doors patio doors sliding doors",
            
            "warranty" or "guarantee" => "warranty coverage protection guarantee structural",
            "warranty length" => "warranty years coverage duration protection",
            "warranty info" => "limited lifetime warranty structural warranty protection",
            
            "price" or "pricing" or "cost" => "pricing price cost value investment estimate",
            "how much" => "price cost pricing estimate investment",
            "affordable" or "cheap" => "price cost value affordable budget",
            
            "installation" or "install" => "installation install professional service setup",
            "how to install" => "installation process professional installer",
            "service" => "installation service professional warranty locations",
            
            "products" => "windows doors replacement products options",
            "what do you offer" => "products services windows doors replacement",
            
            "features" => "features benefits options specifications performance",
            "benefits" => "benefits features advantages energy efficient",
            "quality" => "quality durable durability materials craftsmanship",
            
            "energy" or "energy efficient" => "energy efficient insulation thermal performance weatherproofing",
            "efficient" => "efficiency energy performance insulation",
            
            // Location-related queries
            "showroom" or "showrooms" => "showroom locations store branches",
            "location" or "locations" => "store locations branches office addresses",
            "store" or "stores" => "store locations branches showroom contact",
            "office" or "offices" => "office location address contact",
            "where" => "location store address contact branches",
            "nearby" or "near me" => "nearby locations closest store contact",
            "contact" => "contact information phone address location",
            "hours" or "open" => "hours of operation location address",
            "address" or "addresses" => "address location contact store",
            
            _ => queryLower
        };
    }    /// <summary>
    /// Expands vague or generic queries to more specific search terms.
    /// Handles possession pronouns (your, my, our) by converting to business context.
    /// </summary>
    private string ExpandQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return query;

        var queryLower = query.ToLower().Trim();

        // Multi-word phrase replacements FIRST (longest phrases first to avoid partial replacements)
        // Critical for common queries like "what are your store hours?"
        var phrases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Hours-related queries (handle early before "your store" substitution)
            { "your store hours", "store hours location times" },
            { "your hours", "store hours location times" },
            { "store hours", "store hours location times" },
            { "business hours", "store hours location times" },
            { "operating hours", "store hours location times" },
            { "what are your hours", "store hours location times" },
            { "when are you open", "store hours location times" },
            
            // Showroom/Location/Store combinations
            { "your showroom", "showroom locations store" },
            { "your location", "store locations branches" },
            { "your store", "store locations branches" },
            { "your stores", "store locations branches" },
            { "your service", "service locations coverage area" },
            { "your area", "service area coverage region" },
            { "your office", "office locations branches" },
            { "your warehouse", "warehouse locations distribution" },
            { "your facility", "facility locations branches" },
            { "your facilities", "facility locations branches" },
            { "our showroom", "showroom locations store" },
            { "our location", "store locations branches" },
            { "our store", "store locations branches" },
            { "our service", "service locations coverage area" },
            { "my location", "store locations branches" },
            { "my nearest location", "nearest store location" },
            { "where are you", "location store address contact" },
            { "where are we", "location store address contact" },
            { "where is", "location address contact store" }
        };

        foreach (var kvp in phrases)
        {
            queryLower = queryLower.Replace(kvp.Key, kvp.Value);
        }

        return queryLower switch
        {
            "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
            "window types" => "vinyl windows wood windows fiberglass windows replacement",
            "window materials" => "vinyl wood fiberglass composite windows",
            
            "doors" or "door" => "replacement doors entry sliding patio french",
            "door types" => "entry doors patio doors sliding doors",
            
            "warranty" or "guarantee" => "warranty coverage protection guarantee structural",
            "warranty length" => "warranty years coverage duration protection",
            "warranty info" => "limited lifetime warranty structural warranty protection",
            
            "price" or "pricing" or "cost" => "pricing price cost value investment estimate",
            "how much" => "price cost pricing estimate investment",
            "affordable" or "cheap" => "price cost value affordable budget",
            
            "installation" or "install" => "installation install professional service setup",
            "how to install" => "installation process professional installer",
            "service" => "installation service professional warranty locations",
            
            "products" => "windows doors replacement products options",
            "what do you offer" => "products services windows doors replacement",
            
            "features" => "features benefits options specifications performance",
            "benefits" => "benefits features advantages energy efficient",
            "quality" => "quality durable durability materials craftsmanship",
            
            "energy" or "energy efficient" => "energy efficient insulation thermal performance weatherproofing",
            "efficient" => "efficiency energy performance insulation",
            
            // Location-related queries
            "showroom" or "showrooms" => "showroom locations store branches",
            "location" or "locations" => "store locations branches office addresses",
            "store" or "stores" => "store locations branches showroom contact",
            "office" or "offices" => "office location address contact",
            "where" => "location store address contact branches",
            "nearby" or "near me" => "nearby locations closest store contact",
            "contact" => "contact information phone address location",
            "hours" or "open" => "hours of operation location address",
            "address" or "addresses" => "address location contact store",
            
            _ => queryLower
        };
    }    /// <summary>
    /// Expands vague or generic queries to more specific search terms.
    /// Handles possession pronouns (your, my, our) by converting to business context.
    /// </summary>
    private string ExpandQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return query;

        var queryLower = query.ToLower().Trim();

        // Multi-word phrase replacements FIRST (longest phrases first to avoid partial replacements)
        // Critical for common queries like "what are your store hours?"
        var phrases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Hours-related queries (handle early before "your store" substitution)
            { "your store hours", "store hours location times" },
            { "your hours", "store hours location times" },
            { "store hours", "store hours location times" },
            { "business hours", "store hours location times" },
            { "operating hours", "store hours location times" },
            { "what are your hours", "store hours location times" },
            { "when are you open", "store hours location times" },
            
            // Showroom/Location/Store combinations
            { "your showroom", "showroom locations store" },
            { "your location", "store locations branches" },
            { "your store", "store locations branches" },
            { "your stores", "store locations branches" },
            { "your service", "service locations coverage area" },
            { "your area", "service area coverage region" },
            { "your office", "office locations branches" },
            { "your warehouse", "warehouse locations distribution" },
            { "your facility", "facility locations branches" },
            { "your facilities", "facility locations branches" },
            { "our showroom", "showroom locations store" },
            { "our location", "store locations branches" },
            { "our store", "store locations branches" },
            { "our service", "service locations coverage area" },
            { "my location", "store locations branches" },
            { "my nearest location", "nearest store location" },
            { "where are you", "location store address contact" },
            { "where are we", "location store address contact" },
            { "where is", "location address contact store" }
        };

        foreach (var kvp in phrases)
        {
            queryLower = queryLower.Replace(kvp.Key, kvp.Value);
        }

        return queryLower switch
        {
            "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
            "window types" => "vinyl windows wood windows fiberglass windows replacement",
            "window materials" => "vinyl wood fiberglass composite windows",
            
            "doors" or "door" => "replacement doors entry sliding patio french",
            "door types" => "entry doors patio doors sliding doors",
            
            "warranty" or "guarantee" => "warranty coverage protection guarantee structural",
            "warranty length" => "warranty years coverage duration protection",
            "warranty info" => "limited lifetime warranty structural warranty protection",
            
            "price" or "pricing" or "cost" => "pricing price cost value investment estimate",
            "how much" => "price cost pricing estimate investment",
            "affordable" or "cheap" => "price cost value affordable budget",
            
            "installation" or "install" => "installation install professional service setup",
            "how to install" => "installation process professional installer",
            "service" => "installation service professional warranty locations",
            
            "products" => "windows doors replacement products options",
            "what do you offer" => "products services windows doors replacement",
            
            "features" => "features benefits options specifications performance",
            "benefits" => "benefits features advantages energy efficient",
            "quality" => "quality durable durability materials craftsmanship",
            
            "energy" or "energy efficient" => "energy efficient insulation thermal performance weatherproofing",
            "efficient" => "efficiency energy performance insulation",
            
            // Location-related queries
            "showroom" or "showrooms" => "showroom locations store branches",
            "location" or "locations" => "store locations branches office addresses",
            "store" or "stores" => "store locations branches showroom contact",
            "office" or "offices" => "office location address contact",
            "where" => "location store address contact branches",
            "nearby" or "near me" => "nearby locations closest store contact",
            "contact" => "contact information phone address location",
            "hours" or "open" => "hours of operation location address",
            "address" or "addresses" => "address location contact store",
            
            _ => queryLower
        };
    }