import "@typespec/http";
import "@typespec/openapi3";

using TypeSpec.Http;

@service(#{ title: "Calendar" })
namespace Calendar;

/** Non-empty text that contains at least one non-whitespace character. */
@minLength(1)
@pattern("\\S")
scalar RequiredText extends string;

/** Meeting type offered by the calendar owner. */
model MeetingType {
  id: RequiredText;
  name: RequiredText;
  description: RequiredText;
  @minValue(1) durationMinutes: int32;
}

/** Error body shared by all rejected requests; clients switch on `code`. */
model ApiError<Code extends string> {
  code: Code;
  message: string;
}

@route("/api/meeting-types")
@post
op createMeetingType(@body request: MeetingType):
  | {
      @statusCode status: 201;
      @body result: MeetingType;
    }
  | {
      @statusCode status: 400;
      @body error: ApiError<"invalid_data">;
    }
  | {
      @statusCode status: 409;
      @body error: ApiError<"meeting_type_exists">;
    };
