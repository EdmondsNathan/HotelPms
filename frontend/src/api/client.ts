import createClient from "openapi-fetch";
import type { paths } from "./schema.generated";

export const api = createClient<paths>({ baseUrl: '/api'})
