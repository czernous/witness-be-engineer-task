using Contracts;

namespace ScheduleNoticeOfLeaseParser.Tests;

public class ScheduleParserTests
{
    [Fact]
    public void Parses_entry_3_simple_wrapped_term()
    {
        var raw = new RawScheduleNoticeOfLease 
        {
            EntryNumber = "3",
            EntryDate = "",
            EntryType = "Schedule of Notices of Leases",
            EntryText =
            [
                "16.08.2013      21 Sheen Road (Ground floor   06.08.2013      TGL383606  ",
                "shop)                         Beginning on               ",
                "and including              ",
                "6.8.2013 and               ",
                "ending on and              ",
                "including                  ",
                "6.8.2023"
            ]
        };

        var e = ScheduleParser.Parse(raw);

        Assert.Equal(3, e.EntryNumber);
        Assert.Null(e.EntryDate);

        Assert.Equal("16.08.2013", e.RegistrationDateAndPlanRef);
        Assert.Equal("21 Sheen Road (Ground floor shop)", e.PropertyDescription);

        Assert.Equal(
            "06.08.2013 Beginning on and including 6.8.2013 and ending on and including 6.8.2023",
            e.DateOfLeaseAndTerm);

        Assert.Equal("TGL383606", e.LesseesTitle);
        Assert.Empty(e.Notes);
    }

    [Fact]
    public void Parses_entry_1_with_plan_ref_and_125_years_term()
    {
        var raw = new RawScheduleNoticeOfLease 
        {
            EntryNumber = "1",
            EntryDate = "",
            EntryType = "Schedule of Notices of Leases",
            EntryText = new List<string>
            {
                "09.07.2009      Endeavour House, 47 Cuba      06.07.2009      EGL557357  ",
                "Edged and       Street, London                125 years from             ",
                "numbered 2 in                                 1.1.2009                   ",
                "blue (part of)"
            }
        };

        var e = ScheduleParser.Parse(raw);

        Assert.Equal(1, e.EntryNumber);
        Assert.Null(e.EntryDate);

        Assert.Equal("09.07.2009 Edged and numbered 2 in blue (part of)", e.RegistrationDateAndPlanRef);
        Assert.Equal("Endeavour House, 47 Cuba Street, London", e.PropertyDescription);
        Assert.Equal("06.07.2009 125 years from 1.1.2009", e.DateOfLeaseAndTerm);
        Assert.Equal("EGL557357", e.LesseesTitle);
        Assert.Empty(e.Notes);
    }

    [Fact]
    public void Parses_entry_with_notes_into_notes_array_and_excludes_from_main_fields()
    {
        var raw = new RawScheduleNoticeOfLease
        {
            EntryNumber = "4",
            EntryDate = "",
            EntryType = "Schedule of Notices of Leases",
            EntryText =
            [
                "24.07.1989      17 Ashworth Close (Ground     01.06.1989      TGL24029   ",
                "Edged and       and First Floor Flat)         125 years from             ",
                "numbered 19                                   1.6.1989                   ",
                "(Part of) in                                                             ",
                "brown                                                                    ",
                "NOTE 1: A Deed of Rectification dated 7 September 1992 made between (1) Orbit Housing Association and (2) John Joseph McMahon Nellie Helen McMahon and John George McMahon is supplemental to the Lease dated 1 June 1989 of 17 Ashworth Close referred to above. The lease actually comprises the second floor flat numbered 24 (Part of) on the filed plan. (Copy Deed filed under TGL24029)",
                "NOTE 2: By a Deed dated 23 May 1996 made between (1) Orbit Housing Association (2) John Joseph McMahon Nellie Helen McMahon and John George McMahon and (3) Britannia Building Society the terms of the lease were varied. (Copy Deed filed under TGL24029).",
                "NOTE 3: A Deed dated 13 February 1997 made between (1) Orbit Housing Association (2) John Joseph McMahon and others and (3) Britannia Building Society is supplemental to the lease. It substitutes a new plan for the original lease plan. (Copy Deed filed under TGL24029)"
            ]
        };

        var e = ScheduleParser.Parse(raw);

        Assert.Equal(4, e.EntryNumber);

        Assert.Equal("24.07.1989 Edged and numbered 19 (Part of) in brown", e.RegistrationDateAndPlanRef);
        Assert.Equal("17 Ashworth Close (Ground and First Floor Flat)", e.PropertyDescription);
        Assert.Equal("01.06.1989 125 years from 1.6.1989", e.DateOfLeaseAndTerm);
        Assert.Equal("TGL24029", e.LesseesTitle);

        Assert.Equal(3, e.Notes.Count);
        Assert.StartsWith("NOTE 1:", e.Notes[0]);
        Assert.StartsWith("NOTE 2:", e.Notes[1]);
        Assert.StartsWith("NOTE 3:", e.Notes[2]);
    }

    [Fact]
    public void Parses_entry_2_with_multiline_to_and_including_term()
    {
        var raw = new RawScheduleNoticeOfLease 
        {
            EntryNumber = "2",
            EntryDate = "",
            EntryType = "Schedule of Notices of Leases",
            EntryText =
            [
                "15.11.2018      Ground Floor Premises         10.10.2018      TGL513556  ",
                "Edged and                                     from 10                    ",
                "numbered 2 in                                 October 2018               ",
                "blue (part of)                                to and                     ",
                "including 19               ",
                "April 2028"
            ]
        };

        var e = ScheduleParser.Parse(raw);

        Assert.Equal(2, e.EntryNumber);

        Assert.Equal("15.11.2018 Edged and numbered 2 in blue (part of)", e.RegistrationDateAndPlanRef);
        Assert.Equal("Ground Floor Premises", e.PropertyDescription);
        Assert.Equal("10.10.2018 from 10 October 2018 to and including 19 April 2028", e.DateOfLeaseAndTerm);
        Assert.Equal("TGL513556", e.LesseesTitle);
        Assert.Empty(e.Notes);
    }

    [Fact]
    public void Does_not_break_on_extra_whitespace()
    {
        var raw1 = new RawScheduleNoticeOfLease 
        {
            EntryNumber = "1",
            EntryDate = "",
            EntryType = "Schedule of Notices of Leases",
            EntryText =
            [
                "09.07.2009      Endeavour House, 47 Cuba      06.07.2009      EGL557357  ",
                "Edged and       Street, London                125 years from             ",
                "numbered 2 in                                 1.1.2009                   ",
                "blue (part of)   "
            ]
        };

        var raw2 = new  RawScheduleNoticeOfLease
        {
            EntryNumber = "1",
            EntryDate = "",
            EntryType = "Schedule of Notices of Leases",
            EntryText =
            [
                "09.07.2009      Endeavour House, 47 Cuba      06.07.2009      EGL557357     ",
                "Edged and       Street,   London                125 years from             ",
                "numbered 2 in                                 1.1.2009                   ",
                "blue (part of)"
            ]
        };

        var a = ScheduleParser.Parse(raw1);
        var b = ScheduleParser.Parse(raw2);

        Assert.Equal(a.RegistrationDateAndPlanRef, b.RegistrationDateAndPlanRef);
        Assert.Equal(a.PropertyDescription, b.PropertyDescription);
        Assert.Equal(a.DateOfLeaseAndTerm, b.DateOfLeaseAndTerm);
        Assert.Equal(a.LesseesTitle, b.LesseesTitle);
    }
}