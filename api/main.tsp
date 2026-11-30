import "@typespec/http";
import "@typespec/openapi3";

using TypeSpec.Http;

@service(#{ title: "Calendar" })
namespace Calendar;

/** Non-empty text that contains at least one non-whitespace character. */
// The pattern is written so that unanchored (JSON Schema) and full-match
// (DataAnnotations) engines agree: the whole text must contain a non-whitespace character.
@minLength(1)
@pattern("[\\s\\S]*\\S[\\s\\S]*")
scalar RequiredText extends string;

/** Meeting type offered by the calendar owner. */
model MeetingType {
  id: RequiredText;
  name: RequiredText;
  description: RequiredText;
  @minValue(1) durationMinutes: int32;
}

/** Error body of a request rejected because its data is invalid; clients switch on `code`. */
model InvalidDataError {
  code: "invalid_data";
  message: string;
}

/** Error body of a request rejected because the meeting type id is taken; clients switch on `code`. */
model MeetingTypeExistsError {
  code: "meeting_type_exists";
  message: string;
}

@route("/api/meeting-types")
@tag("MeetingTypes")
@post
op createMeetingType(@body request: MeetingType):
  | {
      @statusCode status: 201;
      @body result: MeetingType;
    }
  | {
      @statusCode status: 400;
      @body error: InvalidDataError;
    }
  | {
      @statusCode status: 409;
      @body error: MeetingTypeExistsError;
    };

model Slot {
  startsAt: offsetDateTime;
  endsAt: offsetDateTime;
}

model SlotWindow {
  timeZone: string;
  fromDate: plainDate;
  throughDate: plainDate;
  slots: Slot[];
}

model MeetingTypeNotFoundError {
  code: "meeting_type_not_found";
  message: string;
}

@route("/api/meeting-types")
@tag("MeetingTypes")
@get
op listMeetingTypes(): MeetingType[];

@route("/api/meeting-types/{id}/slots")
@tag("MeetingTypes")
@get
op listSlots(@path id: string):
  | {
      @statusCode status: 200;
      @body result: SlotWindow;
    }
  | {
      @statusCode status: 404;
      @body error: MeetingTypeNotFoundError;
    };
