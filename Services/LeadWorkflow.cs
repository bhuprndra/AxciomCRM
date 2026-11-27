public static class LeadWorkflow {
    public static bool Allows(string? old,string next) => old==next || old switch {
        null => next=="New",
        "New" => next is "Contacted" or "Lost" or "Unqualified",
        "Contacted" => next is "Qualified" or "Lost" or "Unqualified",
        "Qualified" => next=="Lost",
        _ => false
    };
}
