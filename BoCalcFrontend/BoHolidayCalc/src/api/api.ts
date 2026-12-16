/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

export enum HolidayAccount {
  Weeks1To5 = "Weeks1To5",
  Week6 = "Week6",
}

export interface CreateDepartmentRequest {
  name: string;
}

export interface CreateEmployeeRequest {
  firstName: string;
  lastName: string;
  orgEmail: string;
  /** @format uuid */
  departmentId: string;
  employmentType: string;
  /** @format date */
  employmentStart: string;
  /** @format date */
  employmentEnd: string | null;
  schedule: WorkScheduleInput;
}

export interface CancelRequestDto {
  reason: string;
}

export interface DecideCancellationDto {
  note: string | null;
}

export interface DecideRequestDto {
  note: string | null;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface PreviewRequestDto {
  account: HolidayAccount;
  /** @format date */
  from: string;
  /** @format date */
  to: string;
}

export interface SubmitRequestDto {
  account: HolidayAccount;
  /** @format date */
  from: string;
  /** @format date */
  to: string;
  note: string | null;
}

export interface UpdateEmployeeRequest {
  firstName: string;
  lastName: string;
  /** @format uuid */
  departmentId: string;
  employmentType: string;
  /** @format date */
  employmentStart: string;
  /** @format date */
  employmentEnd: string | null;
  isActive: boolean;
}

export interface WorkScheduleDayDto {
  /** @format int32 */
  weekday: number;
  /** @pattern ^-?(\d+\.)?\d{2}:\d{2}:\d{2}(\.\d{1,7})?$ */
  startTime: string;
  /** @pattern ^-?(\d+\.)?\d{2}:\d{2}:\d{2}(\.\d{1,7})?$ */
  endTime: string;
}

export interface WorkScheduleInput {
  /** @format date */
  effectiveFrom: string;
  /** @format date */
  effectiveTo: string | null;
  label: string;
  days: WorkScheduleDayDto[];
}

import type {
  AxiosInstance,
  AxiosRequestConfig,
  AxiosResponse,
  HeadersDefaults,
  ResponseType,
} from "axios";
import axios from "axios";

export type QueryParamsType = Record<string | number, any>;

export interface FullRequestParams
  extends Omit<AxiosRequestConfig, "data" | "params" | "url" | "responseType"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseType;
  /** request body */
  body?: unknown;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown>
  extends Omit<AxiosRequestConfig, "data" | "cancelToken"> {
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<AxiosRequestConfig | void> | AxiosRequestConfig | void;
  secure?: boolean;
  format?: ResponseType;
}

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public instance: AxiosInstance;
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private secure?: boolean;
  private format?: ResponseType;

  constructor({
    securityWorker,
    secure,
    format,
    ...axiosConfig
  }: ApiConfig<SecurityDataType> = {}) {
    this.instance = axios.create({
      ...axiosConfig,
      baseURL: axiosConfig.baseURL || "http://localhost:5234/",
    });
    this.secure = secure;
    this.format = format;
    this.securityWorker = securityWorker;
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected mergeRequestParams(
    params1: AxiosRequestConfig,
    params2?: AxiosRequestConfig,
  ): AxiosRequestConfig {
    const method = params1.method || (params2 && params2.method);

    return {
      ...this.instance.defaults,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...((method &&
          this.instance.defaults.headers[
            method.toLowerCase() as keyof HeadersDefaults
          ]) ||
          {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected stringifyFormItem(formItem: unknown) {
    if (typeof formItem === "object" && formItem !== null) {
      return JSON.stringify(formItem);
    } else {
      return `${formItem}`;
    }
  }

  protected createFormData(input: Record<string, unknown>): FormData {
    if (input instanceof FormData) {
      return input;
    }
    return Object.keys(input || {}).reduce((formData, key) => {
      const property = input[key];
      const propertyContent: any[] =
        property instanceof Array ? property : [property];

      for (const formItem of propertyContent) {
        const isFileType = formItem instanceof Blob || formItem instanceof File;
        formData.append(
          key,
          isFileType ? formItem : this.stringifyFormItem(formItem),
        );
      }

      return formData;
    }, new FormData());
  }

  public request = async <T = any, _E = any>({
    secure,
    path,
    type,
    query,
    format,
    body,
    ...params
  }: FullRequestParams): Promise<AxiosResponse<T>> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const responseFormat = format || this.format || undefined;

    if (
      type === ContentType.FormData &&
      body &&
      body !== null &&
      typeof body === "object"
    ) {
      body = this.createFormData(body as Record<string, unknown>);
    }

    if (
      type === ContentType.Text &&
      body &&
      body !== null &&
      typeof body !== "string"
    ) {
      body = JSON.stringify(body);
    }

    return this.instance.request({
      ...requestParams,
      headers: {
        ...(requestParams.headers || {}),
        ...(type ? { "Content-Type": type } : {}),
      },
      params: query,
      responseType: responseFormat,
      data: body,
      url: path,
    });
  };
}

/**
 * @title BoHolidayCalcAPI.API | v1
 * @version 1.0.0
 * @baseUrl http://localhost:5234/
 */
export class HolidayCalcApi<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  auth = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name Login
     * @request POST:/auth/login
     */
    login: (data: LoginRequest, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/auth/login`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetCurrentUser
     * @request GET:/auth/me
     */
    getCurrentUser: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/auth/me`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name OwnerOnlyProbe
     * @request GET:/auth/owner-only
     */
    ownerOnlyProbe: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/auth/owner-only`,
        method: "GET",
        ...params,
      }),
  };
  departments = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetDepartments
     * @request GET:/departments
     */
    getDepartments: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/departments`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name CreateDepartment
     * @request POST:/departments
     */
    createDepartment: (
      data: CreateDepartmentRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/departments`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),
  };
  employees = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetEmployees
     * @request GET:/employees
     */
    getEmployees: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/employees`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name CreateEmployee
     * @request POST:/employees
     */
    createEmployee: (data: CreateEmployeeRequest, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/employees`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetEmployee
     * @request GET:/employees/{id}
     */
    getEmployee: (id: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/employees/${id}`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name UpdateEmployee
     * @request PUT:/employees/{id}
     */
    updateEmployee: (
      id: string,
      data: UpdateEmployeeRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/employees/${id}`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetEmployeeSchedules
     * @request GET:/employees/{id}/schedules
     */
    getEmployeeSchedules: (id: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/employees/${id}/schedules`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name CreateEmployeeSchedule
     * @request POST:/employees/{id}/schedules
     */
    createEmployeeSchedule: (
      id: string,
      data: WorkScheduleInput,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/employees/${id}/schedules`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name PreviewEmployeeHolidayRequest
     * @request POST:/employees/{employeeId}/requests/preview
     */
    previewEmployeeHolidayRequest: (
      employeeId: string,
      data: PreviewRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/employees/${employeeId}/requests/preview`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetEmployeeHolidayRequests
     * @request GET:/employees/{employeeId}/requests
     */
    getEmployeeHolidayRequests: (
      employeeId: string,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/employees/${employeeId}/requests`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetEmployeeBalance
     * @request GET:/employees/{employeeId}/balance
     */
    getEmployeeBalance: (employeeId: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/employees/${employeeId}/balance`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetEmployeeLedger
     * @request GET:/employees/{employeeId}/ledger
     */
    getEmployeeLedger: (employeeId: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/employees/${employeeId}/ledger`,
        method: "GET",
        ...params,
      }),
  };
  requests = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name PreviewOwnHolidayRequest
     * @request POST:/requests/preview
     */
    previewOwnHolidayRequest: (
      data: PreviewRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests/preview`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name SubmitHolidayRequest
     * @request POST:/requests
     */
    submitHolidayRequest: (
      data: SubmitRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetOwnHolidayRequests
     * @request GET:/requests
     */
    getOwnHolidayRequests: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/requests`,
        method: "GET",
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name ApproveHolidayRequest
     * @request POST:/requests/{id}/approve
     */
    approveHolidayRequest: (
      id: string,
      data: DecideRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests/${id}/approve`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name RejectHolidayRequest
     * @request POST:/requests/{id}/reject
     */
    rejectHolidayRequest: (
      id: string,
      data: DecideRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests/${id}/reject`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name SubmitCancellationRequest
     * @request POST:/requests/{id}/cancel
     */
    submitCancellationRequest: (
      id: string,
      data: CancelRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests/${id}/cancel`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name ApproveCancellationRequest
     * @request POST:/requests/{id}/cancel/approve
     */
    approveCancellationRequest: (
      id: string,
      data: DecideCancellationDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests/${id}/cancel/approve`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name RejectCancellationRequest
     * @request POST:/requests/{id}/cancel/reject
     */
    rejectCancellationRequest: (
      id: string,
      data: DecideCancellationDto,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/requests/${id}/cancel/reject`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),
  };
  balance = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetOwnBalance
     * @request GET:/balance
     */
    getOwnBalance: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/balance`,
        method: "GET",
        ...params,
      }),
  };
  ledger = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetOwnLedger
     * @request GET:/ledger
     */
    getOwnLedger: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/ledger`,
        method: "GET",
        ...params,
      }),
  };
  calendar = {
    /**
     * No description
     *
     * @tags BoHolidayCalcAPI.API
     * @name GetCalendar
     * @request GET:/calendar
     */
    getCalendar: (
      query?: {
        /** @format int32 */
        year?: number;
        mode?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/calendar`,
        method: "GET",
        query: query,
        ...params,
      }),
  };
}
