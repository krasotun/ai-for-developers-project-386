import "@typespec/http";
import "@typespec/openapi3";

using TypeSpec.Http;

@service(#{ title: "Calendar" })
namespace Calendar;

@minLength(1)
@pattern("\\S")
scalar RequiredText extends string;

model MeetingType {
  id: RequiredText;
  name: RequiredText;
  description: RequiredText;
  @minValue(1) durationMinutes: int32;
}

model ApiError<Code extends string> {
  code: Code;
  message: string;
}

@route("/api/meeting-types")
@post
op createMeetingType(@body request: MeetingType):
  | { @statusCode status: 201; @body result: MeetingType; }
  | { @statusCode status: 400; @body error: ApiError<"invalid_data">; }
  | { @statusCode status: 409; @body error: ApiError<"meeting_type_exists">; };
